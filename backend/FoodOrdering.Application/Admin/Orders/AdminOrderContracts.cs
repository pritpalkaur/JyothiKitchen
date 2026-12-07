using FluentValidation;
using FoodOrdering.Application.Common.Results;
using FoodOrdering.Domain.Enums;
using FoodOrdering.Domain.Ordering;

namespace FoodOrdering.Application.Admin.Orders;

/// <summary>Query-string filters for <c>GET /api/v1/admin/orders</c>.</summary>
public sealed class AdminOrderQuery
{
    public OrderStatus? Status { get; init; }
    public OrderType? OrderType { get; init; }

    /// <summary>Matches order number, customer name or phone.</summary>
    public string? Search { get; init; }

    /// <summary>First day to include, in Singapore time.</summary>
    public DateOnly? From { get; init; }

    /// <summary>Last day to include, in Singapore time.</summary>
    public DateOnly? To { get; init; }

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed class AdminOrderQueryValidator : AbstractValidator<AdminOrderQuery>
{
    public AdminOrderQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.OrderType).IsInEnum();
        RuleFor(x => x.Search).MaximumLength(100);
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From).When(x => x.From is not null && x.To is not null)
            .WithMessage("'To' must be on or after 'From'.");
    }
}

public sealed record AdminOrderSummaryDto(
    int Id,
    string OrderNumber,
    DateTime PlacedAtUtc,
    DateTime? ScheduledForUtc,
    string CustomerName,
    string CustomerPhone,
    OrderType OrderType,
    OrderStatus Status,
    PaymentMethod PaymentMethod,
    PaymentStatus PaymentStatus,
    decimal Total,
    int ItemCount);

public sealed record AdminOrderItemOptionDto(string GroupName, string ChoiceName, decimal PriceAdjustment);

public sealed record AdminOrderItemDto(
    string Name,
    bool IsDeal,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal,
    string? Notes,
    IReadOnlyList<AdminOrderItemOptionDto> Options);

public sealed record AdminOrderStatusDto(OrderStatus Status, DateTime ChangedAtUtc, string? Note);

public sealed record AdminDeliveryAddressDto(string AddressLine, string? UnitNumber, string? BuildingName, string PostalCode);

public sealed record AdminOrderDetailDto(
    int Id,
    string OrderNumber,
    DateTime PlacedAtUtc,
    DateTime? ScheduledForUtc,
    string CustomerName,
    string CustomerPhone,
    string? CustomerEmail,
    OrderType OrderType,
    AdminDeliveryAddressDto? DeliveryAddress,
    OrderStatus Status,
    PaymentMethod PaymentMethod,
    PaymentStatus PaymentStatus,
    string? Notes,
    decimal Subtotal,
    decimal DeliveryFee,
    decimal Discount,
    decimal Total,
    decimal GstAmount,
    IReadOnlyList<AdminOrderItemDto> Items,
    IReadOnlyList<AdminOrderStatusDto> StatusHistory);

/// <summary>Order criteria for the repository, with dates already converted to a UTC range.</summary>
public sealed record OrderFilter(
    OrderStatus? Status, OrderType? OrderType, string? Search, DateTime? FromUtc, DateTime? ToUtcExclusive, int Page, int PageSize);

/// <summary>Read-only order access (entities untracked).</summary>
public interface IOrderRepository
{
    /// <summary>Orders matching the filter, newest first, with items loaded.</summary>
    Task<(IReadOnlyList<Order> Items, int TotalCount)> GetPagedAsync(OrderFilter filter, CancellationToken cancellationToken = default);

    /// <summary>An order with items, options and status history loaded.</summary>
    Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
}

public static class AdminOrderErrors
{
    public static Error NotFound(int id) => Error.NotFound("order_not_found", $"No order found with id {id}.");
}
