using FoodOrdering.Domain.Common;
using FoodOrdering.Domain.Enums;

namespace FoodOrdering.Domain.Ordering;

/// <summary>One entry in an order's tracking timeline.</summary>
public class OrderStatusHistory : BaseEntity
{
    private OrderStatusHistory() { } // EF Core

    internal OrderStatusHistory(OrderStatus status, DateTime changedAtUtc, string? note)
    {
        Status = status;
        ChangedAtUtc = changedAtUtc;
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
    }

    public int OrderId { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTime ChangedAtUtc { get; private set; }
    public string? Note { get; private set; }
}
