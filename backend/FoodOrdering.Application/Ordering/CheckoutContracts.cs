using FluentValidation;
using FoodOrdering.Application.Common.Results;
using FoodOrdering.Application.Common.Validation;
using FoodOrdering.Domain.Catalog;
using FoodOrdering.Domain.Enums;
using FoodOrdering.Domain.Ordering;

namespace FoodOrdering.Application.Ordering;

// ---------- Requests ----------

/// <summary>Dishes picked for one slot of a deal, e.g. slot "Choose 2 curries" → two menu item ids.</summary>
public sealed record DealSlotSelectionRequest(int SlotId, IReadOnlyList<int> MenuItemIds);

/// <summary>
/// One cart line: either a dish (<see cref="MenuItemSlug"/> + option choices) or a deal
/// (<see cref="DealSlug"/> + a selection per slot). The client never sends prices.
/// </summary>
public sealed record CartLineRequest(
    string? MenuItemSlug,
    string? DealSlug,
    int Quantity,
    IReadOnlyList<int>? OptionChoiceIds = null,
    IReadOnlyList<DealSlotSelectionRequest>? DealSelections = null,
    string? Notes = null);

public sealed record QuoteRequest(OrderType OrderType, IReadOnlyList<CartLineRequest> Items);

public sealed record ContactRequest(string Name, string PhoneNumber, string? Email);

public sealed record AddressRequest(string AddressLine, string? UnitNumber, string? BuildingName, string PostalCode);

/// <param name="ExpectedTotal">The total the customer saw (from the last quote). If the server total differs, the order is refused with 409 <c>price_changed</c>.</param>
public sealed record PlaceOrderRequest(
    OrderType OrderType,
    IReadOnlyList<CartLineRequest> Items,
    ContactRequest Contact,
    AddressRequest? DeliveryAddress,
    PaymentMethod PaymentMethod,
    string? Notes,
    decimal ExpectedTotal);

// ---------- Responses ----------

/// <param name="Index">Position of the line in the request, so the client can match problems to cart lines.</param>
/// <param name="Problem">Why this line can't be ordered (e.g. sold out); such lines are excluded from the totals.</param>
public sealed record QuoteLineDto(
    int Index,
    string Name,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal,
    IReadOnlyList<string> Details,
    string? Problem);

/// <param name="Issues">Order-level reasons the order can't be placed yet (store closed, below delivery minimum, line problems).</param>
public sealed record QuoteDto(
    IReadOnlyList<QuoteLineDto> Lines,
    OrderType OrderType,
    decimal Subtotal,
    decimal DeliveryFee,
    decimal Total,
    decimal GstAmount,
    decimal MinimumDeliveryOrder,
    decimal? AmountToFreeDelivery,
    int EstimatedMinutes,
    bool CanPlaceOrder,
    IReadOnlyList<string> Issues);

public sealed record OrderConfirmationItemDto(string Name, int Quantity, decimal UnitPrice, decimal LineTotal, IReadOnlyList<string> Details, string? Notes);

public sealed record OrderConfirmationStatusDto(OrderStatus Status, DateTime ChangedAtUtc);

/// <summary>What the customer sees after ordering. Looked up by the non-guessable public id; the phone number is masked.</summary>
public sealed record OrderConfirmationDto(
    Guid PublicId,
    string OrderNumber,
    DateTime PlacedAtUtc,
    DateTime EstimatedReadyAtUtc,
    OrderStatus Status,
    OrderType OrderType,
    string CustomerName,
    string MaskedPhone,
    AddressRequest? DeliveryAddress,
    PaymentMethod PaymentMethod,
    PaymentStatus PaymentStatus,
    string? Notes,
    IReadOnlyList<OrderConfirmationItemDto> Items,
    decimal Subtotal,
    decimal DeliveryFee,
    decimal Total,
    decimal GstAmount,
    IReadOnlyList<OrderConfirmationStatusDto> StatusHistory,
    string StorePhone);

// ---------- Validation ----------

public static class CheckoutLimits
{
    public const int MaxLines = 30;
    public const int MaxQuantity = 20;
}

public sealed class CartLineRequestValidator : AbstractValidator<CartLineRequest>
{
    public CartLineRequestValidator()
    {
        RuleFor(x => x).Must(x => (x.MenuItemSlug is null) != (x.DealSlug is null))
            .OverridePropertyName("item").WithMessage("Each line must be either a dish or a deal.");
        RuleFor(x => x.MenuItemSlug).MaximumLength(170);
        RuleFor(x => x.DealSlug).MaximumLength(170);
        RuleFor(x => x.Quantity).InclusiveBetween(1, CheckoutLimits.MaxQuantity);
        RuleFor(x => x.OptionChoiceIds).Must(ids => ids is null || ids.Count <= 30);
        RuleFor(x => x.DealSelections).Must(s => s is null || s.Count <= 10);
        RuleForEach(x => x.DealSelections).ChildRules(s =>
            s.RuleFor(x => x.MenuItemIds).NotNull().Must(ids => ids is null || ids.Count <= 10));
        RuleFor(x => x.Notes).MaximumLength(300);
    }
}

public sealed class QuoteRequestValidator : AbstractValidator<QuoteRequest>
{
    public QuoteRequestValidator()
    {
        RuleFor(x => x.OrderType).IsInEnum();
        RuleFor(x => x.Items).NotEmpty().WithMessage("Your cart is empty.")
            .Must(i => i is null || i.Count <= CheckoutLimits.MaxLines).WithMessage($"At most {CheckoutLimits.MaxLines} lines per order.");
        RuleForEach(x => x.Items).SetValidator(new CartLineRequestValidator());
    }
}

public sealed class PlaceOrderRequestValidator : AbstractValidator<PlaceOrderRequest>
{
    public PlaceOrderRequestValidator()
    {
        RuleFor(x => x.OrderType).IsInEnum();
        RuleFor(x => x.Items).NotEmpty().WithMessage("Your cart is empty.")
            .Must(i => i is null || i.Count <= CheckoutLimits.MaxLines).WithMessage($"At most {CheckoutLimits.MaxLines} lines per order.");
        RuleForEach(x => x.Items).SetValidator(new CartLineRequestValidator());

        RuleFor(x => x.Contact).NotNull();
        RuleFor(x => x.Contact.Name).NotEmpty().WithMessage("Enter your name.").MaximumLength(100).When(x => x.Contact is not null);
        RuleFor(x => x.Contact.PhoneNumber).SingaporePhoneNumber().When(x => x.Contact is not null);
        RuleFor(x => x.Contact.Email).EmailAddress().MaximumLength(256)
            .When(x => x.Contact is not null && !string.IsNullOrWhiteSpace(x.Contact.Email));

        RuleFor(x => x.DeliveryAddress).NotNull().WithMessage("Enter a delivery address.").When(x => x.OrderType == OrderType.Delivery);
        When(x => x.OrderType == OrderType.Delivery && x.DeliveryAddress is not null, () =>
        {
            RuleFor(x => x.DeliveryAddress!.AddressLine).NotEmpty().WithMessage("Enter your street address.").MaximumLength(200);
            RuleFor(x => x.DeliveryAddress!.UnitNumber).MaximumLength(20);
            RuleFor(x => x.DeliveryAddress!.BuildingName).MaximumLength(100);
            RuleFor(x => x.DeliveryAddress!.PostalCode).SingaporePostalCode();
        });

        RuleFor(x => x.PaymentMethod).IsInEnum()
            .Must((req, method) => method == (req.OrderType == OrderType.Delivery ? PaymentMethod.CashOnDelivery : PaymentMethod.PayAtCounter))
            .WithMessage(req => req.OrderType == OrderType.Delivery
                ? "Delivery orders are paid in cash on delivery."
                : "Pickup orders are paid at the counter.");
        RuleFor(x => x.Notes).MaximumLength(500);
        RuleFor(x => x.ExpectedTotal).GreaterThanOrEqualTo(0);
    }
}

// ---------- Ports ----------

/// <summary>Loads the catalogue entities needed to price a cart (untracked).</summary>
public interface ICheckoutCatalogueRepository
{
    /// <summary>Menu items with category and option groups + choices loaded.</summary>
    Task<IReadOnlyList<MenuItem>> GetMenuItemsBySlugsAsync(IReadOnlyCollection<string> slugs, CancellationToken cancellationToken = default);

    /// <summary>Deals with slots and eligible items (with their category) loaded.</summary>
    Task<IReadOnlyList<Deal>> GetDealsBySlugsAsync(IReadOnlyCollection<string> slugs, CancellationToken cancellationToken = default);
}

/// <summary>Write side of orders for checkout.</summary>
public interface ICheckoutOrderRepository
{
    Task<bool> OrderNumberExistsAsync(string orderNumber, CancellationToken cancellationToken = default);
    void Add(Order order);

    /// <summary>An order with items, options and status history loaded.</summary>
    Task<Order?> GetByPublicIdAsync(Guid publicId, CancellationToken cancellationToken = default);
}

/// <summary>Bound from "Ordering".</summary>
public sealed class OrderingOptions
{
    public const string SectionName = "Ordering";

    /// <summary>Accept orders outside opening hours. For local development and testing only.</summary>
    public bool AllowOrdersWhenClosed { get; set; }
}

public static class CheckoutErrors
{
    public static readonly Error StoreNotConfigured = Error.NotFound("store_not_configured", "Store settings have not been configured.");
    public static Error CannotPlaceOrder(string reason) => Error.BusinessRule("order_not_placeable", reason);
    public static readonly Error PriceChanged = Error.Conflict("price_changed",
        "Prices or availability changed since you reviewed your order. Please check the updated total and place the order again.");
    public static Error OrderNotFound(Guid publicId) => Error.NotFound("order_not_found", "We couldn't find that order.");
}
