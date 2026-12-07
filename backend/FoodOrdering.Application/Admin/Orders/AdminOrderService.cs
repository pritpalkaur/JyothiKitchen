using FoodOrdering.Application.Common.Results;
using FoodOrdering.Application.Common.Time;
using FoodOrdering.Domain.Ordering;

namespace FoodOrdering.Application.Admin.Orders;

public interface IAdminOrderService
{
    Task<PagedResult<AdminOrderSummaryDto>> GetOrdersAsync(AdminOrderQuery query, CancellationToken cancellationToken = default);
    Task<Result<AdminOrderDetailDto>> GetOrderAsync(int id, CancellationToken cancellationToken = default);
}

internal sealed class AdminOrderService(IOrderRepository repository) : IAdminOrderService
{
    public async Task<PagedResult<AdminOrderSummaryDto>> GetOrdersAsync(AdminOrderQuery query, CancellationToken cancellationToken = default)
    {
        var filter = new OrderFilter(
            query.Status,
            query.OrderType,
            string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(),
            query.From is { } from ? StartOfSingaporeDayUtc(from) : null,
            query.To is { } to ? StartOfSingaporeDayUtc(to.AddDays(1)) : null,
            query.Page,
            query.PageSize);

        var (orders, total) = await repository.GetPagedAsync(filter, cancellationToken);
        return new PagedResult<AdminOrderSummaryDto>(orders.Select(ToSummary).ToList(), query.Page, query.PageSize, total);
    }

    public async Task<Result<AdminOrderDetailDto>> GetOrderAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await repository.GetByIdAsync(id, cancellationToken);
        return order is null ? AdminOrderErrors.NotFound(id) : ToDetail(order);
    }

    private static DateTime StartOfSingaporeDayUtc(DateOnly day) =>
        TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified), SingaporeTime.Zone);

    private static AdminOrderSummaryDto ToSummary(Order o) => new(
        o.Id, o.OrderNumber, o.PlacedAtUtc, o.ScheduledForUtc, o.Contact.Name, o.Contact.PhoneNumber,
        o.OrderType, o.Status, o.PaymentMethod, o.PaymentStatus, o.Total, o.Items.Sum(i => i.Quantity));

    private static AdminOrderDetailDto ToDetail(Order o) => new(
        o.Id, o.OrderNumber, o.PlacedAtUtc, o.ScheduledForUtc,
        o.Contact.Name, o.Contact.PhoneNumber, o.Contact.Email,
        o.OrderType,
        o.DeliveryAddress is { } a ? new AdminDeliveryAddressDto(a.AddressLine, a.UnitNumber, a.BuildingName, a.PostalCode) : null,
        o.Status, o.PaymentMethod, o.PaymentStatus, o.Notes,
        o.Subtotal, o.DeliveryFee, o.Discount, o.Total, o.GstAmount,
        o.Items.OrderBy(i => i.Id).Select(i => new AdminOrderItemDto(
            i.Name, i.DealId is not null, i.Quantity, i.UnitPrice, i.LineTotal, i.Notes,
            i.Options.OrderBy(op => op.Id).Select(op => new AdminOrderItemOptionDto(op.GroupName, op.ChoiceName, op.PriceAdjustment)).ToList()))
            .ToList(),
        o.StatusHistory.OrderBy(h => h.ChangedAtUtc).Select(h => new AdminOrderStatusDto(h.Status, h.ChangedAtUtc, h.Note)).ToList());
}
