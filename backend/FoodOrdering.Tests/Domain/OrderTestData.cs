using FoodOrdering.Domain.Enums;
using FoodOrdering.Domain.Ordering;

namespace FoodOrdering.Tests.Domain;

internal static class OrderTestData
{
    public static readonly DateTime Now = new(2026, 12, 7, 4, 0, 0, DateTimeKind.Utc);

    public static CustomerContact Contact() => new("Priya Nair", "+6591234567", "priya@example.com");

    public static DeliveryAddress Address() => new("Blk 123 Ang Mo Kio Ave 3", "#05-123", null, "560123");

    public static OrderItem ButterChicken(int qty = 1, params OrderItemOption[] options) =>
        OrderItem.ForMenuItem(1, "Butter Chicken", 14.90m, qty, options);

    public static Order DeliveryOrder(decimal deliveryFee = 5m, decimal discount = 0m, params OrderItem[] items) =>
        Order.Place("JK-0001", null, Contact(), OrderType.Delivery, Address(),
            items.Length > 0 ? items : [ButterChicken()],
            deliveryFee, discount, 0.09m, PaymentMethod.CashOnDelivery, Now);

    public static Order PickupOrder() =>
        Order.Place("JK-0002", "user-1", Contact(), OrderType.Pickup, null, [ButterChicken()],
            0m, 0m, 0.09m, PaymentMethod.PayAtCounter, Now);
}
