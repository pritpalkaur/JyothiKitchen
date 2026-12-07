using System.Security.Cryptography;
using FoodOrdering.Application.Common.Interfaces;
using FoodOrdering.Application.Common.Results;
using FoodOrdering.Application.Common.Time;
using FoodOrdering.Domain.Common;
using FoodOrdering.Domain.Enums;
using FoodOrdering.Domain.Ordering;
using FoodOrdering.Domain.Store;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FoodOrdering.Application.Ordering;

public interface ICheckoutService
{
    /// <summary>Server-side price of a cart, with any problems that would stop the order.</summary>
    Task<Result<QuoteDto>> QuoteAsync(QuoteRequest request, CancellationToken cancellationToken = default);

    Task<Result<OrderConfirmationDto>> PlaceOrderAsync(PlaceOrderRequest request, CancellationToken cancellationToken = default);

    Task<Result<OrderConfirmationDto>> GetOrderAsync(Guid publicId, CancellationToken cancellationToken = default);
}

internal sealed class CheckoutService(
    ICheckoutCatalogueRepository catalogue,
    ICheckoutOrderRepository orders,
    IStoreSettingsRepository storeSettings,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    IOptions<OrderingOptions> options,
    ILogger<CheckoutService> logger) : ICheckoutService
{
    private const string OrderNumberAlphabet = "ACDEFHJKMNPRTUVWXY34679"; // no look-alikes (0/O, 1/I/L, 2/Z, 5/S, 8/B)

    public async Task<Result<QuoteDto>> QuoteAsync(QuoteRequest request, CancellationToken cancellationToken = default)
    {
        var settings = await storeSettings.GetAsync(track: false, cancellationToken);
        if (settings is null) return CheckoutErrors.StoreNotConfigured;

        var lines = await new OrderPricer(catalogue).PriceAsync(request.Items, Now, cancellationToken);
        return BuildQuote(request.OrderType, lines, settings);
    }

    public async Task<Result<OrderConfirmationDto>> PlaceOrderAsync(PlaceOrderRequest request, CancellationToken cancellationToken = default)
    {
        var settings = await storeSettings.GetAsync(track: false, cancellationToken);
        if (settings is null) return CheckoutErrors.StoreNotConfigured;

        var now = Now;
        var lines = await new OrderPricer(catalogue).PriceAsync(request.Items, now, cancellationToken);
        var quote = BuildQuote(request.OrderType, lines, settings);
        if (!quote.CanPlaceOrder) return CheckoutErrors.CannotPlaceOrder(quote.Issues[0]);
        if (quote.Total != Money.Round(request.ExpectedTotal)) return CheckoutErrors.PriceChanged;

        var contact = new CustomerContact(
            request.Contact.Name,
            Common.Validation.PhoneNumberNormalizer.Normalize(request.Contact.PhoneNumber)!,
            request.Contact.Email);
        var address = request.OrderType == OrderType.Delivery && request.DeliveryAddress is { } a
            ? new DeliveryAddress(a.AddressLine, a.UnitNumber, a.BuildingName, a.PostalCode.Trim())
            : null;

        var order = Order.Place(
            await NewOrderNumberAsync(cancellationToken),
            customerId: null, // guest checkout; customer accounts come later
            contact,
            request.OrderType,
            address,
            lines.Select(l => l.Item!),
            quote.DeliveryFee,
            discount: 0m,
            settings.GstRate,
            request.PaymentMethod,
            now,
            notes: request.Notes);

        orders.Add(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Order {OrderNumber} placed: {OrderType}, {ItemCount} items, total {Total}",
            order.OrderNumber, order.OrderType, order.Items.Sum(i => i.Quantity), order.Total);

        return ToConfirmation(order, settings);
    }

    public async Task<Result<OrderConfirmationDto>> GetOrderAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        var order = await orders.GetByPublicIdAsync(publicId, cancellationToken);
        if (order is null) return CheckoutErrors.OrderNotFound(publicId);

        var settings = await storeSettings.GetAsync(track: false, cancellationToken);
        if (settings is null) return CheckoutErrors.StoreNotConfigured;
        return ToConfirmation(order, settings);
    }

    private DateTime Now => timeProvider.GetUtcNow().UtcDateTime;

    private QuoteDto BuildQuote(OrderType orderType, IReadOnlyList<PricedLine> lines, StoreSettings settings)
    {
        var subtotal = OrderPricer.Subtotal(lines);
        var isDelivery = orderType == OrderType.Delivery;
        var hasItems = lines.Any(l => l.Item is not null);
        var deliveryFee = isDelivery && hasItems ? settings.CalculateDeliveryFee(subtotal) : 0m;
        var total = Money.Round(subtotal + deliveryFee);

        var issues = new List<string>();
        if (!settings.IsAcceptingOrders)
            issues.Add("We're not taking online orders right now. Please call us.");
        else if (!options.Value.AllowOrdersWhenClosed && !settings.IsOpenAt(SingaporeTime.FromUtc(Now)))
            issues.Add(ClosedMessage(settings));

        issues.AddRange(lines.Where(l => l.Problem is not null).Select(l => l.Problem!));
        if (!hasItems && lines.All(l => l.Problem is null)) issues.Add("Your cart is empty.");
        if (isDelivery && hasItems && subtotal < settings.MinimumDeliveryOrder)
            issues.Add($"Delivery orders need at least S${settings.MinimumDeliveryOrder:0.00} of food. Add S${settings.MinimumDeliveryOrder - subtotal:0.00} more or choose self-pickup.");

        decimal? toFree = isDelivery && settings.FreeDeliveryThreshold is { } threshold && subtotal < threshold
            ? Money.Round(threshold - subtotal)
            : null;

        return new QuoteDto(
            lines.Select(l => new QuoteLineDto(
                l.Index, l.Name, l.Quantity,
                l.Item?.UnitPrice ?? 0m, l.Item?.LineTotal ?? 0m,
                l.Details, l.Problem)).ToList(),
            orderType,
            subtotal,
            deliveryFee,
            total,
            Money.GstPortion(total, settings.GstRate),
            settings.MinimumDeliveryOrder,
            toFree,
            isDelivery ? settings.DeliveryEstimateMinutes : settings.PickupPrepMinutes,
            issues.Count == 0,
            issues);
    }

    private string ClosedMessage(StoreSettings settings)
    {
        var local = SingaporeTime.FromUtc(Now);
        var today = settings.OpeningHours.FirstOrDefault(h => h.DayOfWeek == local.DayOfWeek);
        if (today is { IsClosed: false } && TimeOnly.FromDateTime(local) < today.OpensAt)
            return $"We're closed right now. We open today at {today.OpensAt:HH\\:mm}.";
        return "We're closed right now. Please order during opening hours.";
    }

    private async Task<string> NewOrderNumberAsync(CancellationToken cancellationToken)
    {
        // Random rather than sequential so order numbers don't reveal sales volume.
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var number = "JK-" + RandomNumberGenerator.GetString(OrderNumberAlphabet, 6);
            if (!await orders.OrderNumberExistsAsync(number, cancellationToken)) return number;
        }

        throw new InvalidOperationException("Could not generate a unique order number.");
    }

    private static OrderConfirmationDto ToConfirmation(Order o, StoreSettings settings)
    {
        var minutes = o.OrderType == OrderType.Delivery ? settings.DeliveryEstimateMinutes : settings.PickupPrepMinutes;
        var phone = o.Contact.PhoneNumber;

        return new OrderConfirmationDto(
            o.PublicId,
            o.OrderNumber,
            o.PlacedAtUtc,
            (o.ScheduledForUtc ?? o.PlacedAtUtc).AddMinutes(minutes),
            o.Status,
            o.OrderType,
            o.Contact.Name,
            phone.Length > 4 ? $"•••• {phone[^4..]}" : phone,
            o.DeliveryAddress is { } a ? new AddressRequest(a.AddressLine, a.UnitNumber, a.BuildingName, a.PostalCode) : null,
            o.PaymentMethod,
            o.PaymentStatus,
            o.Notes,
            o.Items.OrderBy(i => i.Id).Select(i => new OrderConfirmationItemDto(
                i.Name, i.Quantity, i.UnitPrice, i.LineTotal,
                i.Options.OrderBy(op => op.Id).GroupBy(op => op.GroupName)
                    .Select(g => $"{g.Key}: {string.Join(", ", g.Select(op => op.ChoiceName))}").ToList(),
                i.Notes)).ToList(),
            o.Subtotal,
            o.DeliveryFee,
            o.Total,
            o.GstAmount,
            o.StatusHistory.OrderBy(h => h.ChangedAtUtc).Select(h => new OrderConfirmationStatusDto(h.Status, h.ChangedAtUtc)).ToList(),
            settings.PhoneNumber);
    }
}
