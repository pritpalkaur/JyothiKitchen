using FoodOrdering.Domain.Common;
using FoodOrdering.Domain.Enums;

namespace FoodOrdering.Domain.Ordering;

/// <summary>
/// Order aggregate root. All state changes go through methods so totals, GST and the
/// status lifecycle can never become inconsistent.
/// </summary>
public class Order : AuditableEntity
{
    private readonly List<OrderItem> _items = [];
    private readonly List<OrderStatusHistory> _statusHistory = [];

    private Order() { } // EF Core

    /// <summary>Non-guessable id used in tracking links.</summary>
    public Guid PublicId { get; private set; }
    public string OrderNumber { get; private set; } = null!;

    /// <summary>Identity user id; null for guest checkout.</summary>
    public string? CustomerId { get; private set; }
    public CustomerContact Contact { get; private set; } = null!;

    public OrderType OrderType { get; private set; }
    public DeliveryAddress? DeliveryAddress { get; private set; }

    /// <summary>Requested delivery/pickup time; null means as soon as possible.</summary>
    public DateTime? ScheduledForUtc { get; private set; }
    public DateTime PlacedAtUtc { get; private set; }

    public OrderStatus Status { get; private set; }
    public PaymentMethod PaymentMethod { get; private set; }
    public PaymentStatus PaymentStatus { get; private set; }
    public string? Notes { get; private set; }

    public decimal Subtotal { get; private set; }
    public decimal DeliveryFee { get; private set; }
    public decimal Discount { get; private set; }

    /// <summary>Amount payable, GST inclusive.</summary>
    public decimal Total { get; private set; }
    public decimal GstRate { get; private set; }

    /// <summary>GST contained in <see cref="Total"/> (for the tax invoice).</summary>
    public decimal GstAmount { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();
    public IReadOnlyCollection<OrderStatusHistory> StatusHistory => _statusHistory.AsReadOnly();

    public static Order Place(
        string orderNumber,
        string? customerId,
        CustomerContact contact,
        OrderType orderType,
        DeliveryAddress? deliveryAddress,
        IEnumerable<OrderItem> items,
        decimal deliveryFee,
        decimal discount,
        decimal gstRate,
        PaymentMethod paymentMethod,
        DateTime placedAtUtc,
        DateTime? scheduledForUtc = null,
        string? notes = null)
    {
        if (string.IsNullOrWhiteSpace(orderNumber)) throw new DomainException("Order number is required.");
        ArgumentNullException.ThrowIfNull(contact);

        var itemList = items?.ToList() ?? [];
        if (itemList.Count == 0) throw new DomainException("An order must contain at least one item.");

        if (orderType == OrderType.Delivery && deliveryAddress is null)
            throw new DomainException("A delivery address is required for delivery orders.");
        if (orderType == OrderType.Pickup && deliveryFee != 0)
            throw new DomainException("Pickup orders cannot have a delivery fee.");
        if (paymentMethod == PaymentMethod.CashOnDelivery && orderType != OrderType.Delivery)
            throw new DomainException("Cash on delivery is only available for delivery orders.");
        if (paymentMethod == PaymentMethod.PayAtCounter && orderType != OrderType.Pickup)
            throw new DomainException("Pay at counter is only available for pickup orders.");

        if (deliveryFee < 0) throw new DomainException("Delivery fee cannot be negative.");
        if (discount < 0) throw new DomainException("Discount cannot be negative.");
        if (gstRate is < 0 or >= 1) throw new DomainException("GST rate must be between 0 and 1.");
        if (scheduledForUtc is not null && scheduledForUtc < placedAtUtc)
            throw new DomainException("Scheduled time cannot be in the past.");

        var order = new Order
        {
            PublicId = Guid.NewGuid(),
            OrderNumber = orderNumber.Trim(),
            CustomerId = customerId,
            Contact = contact,
            OrderType = orderType,
            DeliveryAddress = orderType == OrderType.Delivery ? deliveryAddress : null,
            ScheduledForUtc = scheduledForUtc,
            PlacedAtUtc = placedAtUtc,
            Status = OrderStatus.Placed,
            PaymentMethod = paymentMethod,
            PaymentStatus = PaymentStatus.Pending,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            DeliveryFee = Money.Round(deliveryFee),
            GstRate = gstRate,
        };

        order._items.AddRange(itemList);
        order.Subtotal = Money.Round(itemList.Sum(i => i.LineTotal));
        order.Discount = Math.Min(Money.Round(discount), order.Subtotal);
        order.Total = Money.Round(order.Subtotal + order.DeliveryFee - order.Discount);
        order.GstAmount = Money.GstPortion(order.Total, gstRate);
        order._statusHistory.Add(new OrderStatusHistory(OrderStatus.Placed, placedAtUtc, null));

        return order;
    }

    /// <summary>Statuses this order may move to next.</summary>
    public IReadOnlyList<OrderStatus> AllowedNextStatuses() => Status switch
    {
        OrderStatus.Placed => [OrderStatus.Confirmed, OrderStatus.Cancelled],
        OrderStatus.Confirmed => [OrderStatus.Preparing, OrderStatus.Cancelled],
        OrderStatus.Preparing => OrderType == OrderType.Delivery
            ? [OrderStatus.OutForDelivery]
            : [OrderStatus.ReadyForPickup],
        OrderStatus.OutForDelivery or OrderStatus.ReadyForPickup => [OrderStatus.Completed],
        _ => [],
    };

    public bool CanTransitionTo(OrderStatus newStatus) => AllowedNextStatuses().Contains(newStatus);

    /// <summary>Customers may cancel only before the kitchen has accepted the order.</summary>
    public bool CanBeCancelledByCustomer => Status == OrderStatus.Placed;

    public void ChangeStatus(OrderStatus newStatus, DateTime changedAtUtc, string? note = null)
    {
        if (!CanTransitionTo(newStatus))
            throw new DomainException($"Cannot change order status from {Status} to {newStatus}.");

        Status = newStatus;
        _statusHistory.Add(new OrderStatusHistory(newStatus, changedAtUtc, note));

        // Cash is collected on handover.
        if (newStatus == OrderStatus.Completed
            && PaymentMethod is PaymentMethod.CashOnDelivery or PaymentMethod.PayAtCounter)
        {
            PaymentStatus = PaymentStatus.Paid;
        }
    }

    public void Cancel(DateTime cancelledAtUtc, string? reason = null) =>
        ChangeStatus(OrderStatus.Cancelled, cancelledAtUtc, reason);

    public void MarkAsPaid()
    {
        if (Status == OrderStatus.Cancelled) throw new DomainException("A cancelled order cannot be marked as paid.");
        PaymentStatus = PaymentStatus.Paid;
    }
}
