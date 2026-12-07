using FoodOrdering.Domain.Common;
using FoodOrdering.Domain.Enums;
using FoodOrdering.Domain.Ordering;
using Shouldly;
using static FoodOrdering.Tests.Domain.OrderTestData;

namespace FoodOrdering.Tests.Domain;

public class OrderTests
{
    [Fact]
    public void Place_CalculatesTotalsAndGst()
    {
        var order = DeliveryOrder(deliveryFee: 5m, discount: 0m,
            ButterChicken(2), OrderItem.ForMenuItem(2, "Garlic Naan", 4.00m, 3));

        order.Subtotal.ShouldBe(41.80m);            // 29.80 + 12.00
        order.DeliveryFee.ShouldBe(5m);
        order.Total.ShouldBe(46.80m);
        order.GstAmount.ShouldBe(3.86m);            // 46.80 × 9/109 = 3.864…
        order.Status.ShouldBe(OrderStatus.Placed);
        order.PaymentStatus.ShouldBe(PaymentStatus.Pending);
        order.StatusHistory.Single().Status.ShouldBe(OrderStatus.Placed);
        order.PublicId.ShouldNotBe(Guid.Empty);
    }

    [Fact]
    public void Place_DiscountCannotExceedSubtotal()
    {
        var order = DeliveryOrder(deliveryFee: 5m, discount: 100m);

        order.Discount.ShouldBe(14.90m);
        order.Total.ShouldBe(5m);
    }

    [Fact]
    public void Place_Delivery_RequiresAddress() =>
        Should.Throw<DomainException>(() => Order.Place("JK-1", null, Contact(), OrderType.Delivery, null,
            [ButterChicken()], 5m, 0m, 0.09m, PaymentMethod.CashOnDelivery, Now));

    [Fact]
    public void Place_Pickup_IgnoresAddress_AndRejectsDeliveryFee()
    {
        var order = Order.Place("JK-1", null, Contact(), OrderType.Pickup, Address(),
            [ButterChicken()], 0m, 0m, 0.09m, PaymentMethod.PayAtCounter, Now);
        order.DeliveryAddress.ShouldBeNull();

        Should.Throw<DomainException>(() => Order.Place("JK-1", null, Contact(), OrderType.Pickup, null,
            [ButterChicken()], 5m, 0m, 0.09m, PaymentMethod.PayAtCounter, Now));
    }

    [Fact]
    public void Place_RequiresAtLeastOneItem() =>
        Should.Throw<DomainException>(() => Order.Place("JK-1", null, Contact(), OrderType.Pickup, null,
            [], 0m, 0m, 0.09m, PaymentMethod.PayAtCounter, Now));

    [Theory]
    [InlineData(OrderType.Pickup, PaymentMethod.CashOnDelivery)]
    [InlineData(OrderType.Delivery, PaymentMethod.PayAtCounter)]
    public void Place_RejectsPaymentMethodThatDoesNotMatchOrderType(OrderType type, PaymentMethod method) =>
        Should.Throw<DomainException>(() => Order.Place("JK-1", null, Contact(), type,
            type == OrderType.Delivery ? Address() : null, [ButterChicken()], 0m, 0m, 0.09m, method, Now));

    [Fact]
    public void Place_RejectsScheduledTimeInThePast() =>
        Should.Throw<DomainException>(() => Order.Place("JK-1", null, Contact(), OrderType.Pickup, null,
            [ButterChicken()], 0m, 0m, 0.09m, PaymentMethod.PayAtCounter, Now, scheduledForUtc: Now.AddMinutes(-1)));

    [Fact]
    public void DeliveryLifecycle_CompletesAndMarksCashAsPaid()
    {
        var order = DeliveryOrder();

        order.ChangeStatus(OrderStatus.Confirmed, Now.AddMinutes(1));
        order.ChangeStatus(OrderStatus.Preparing, Now.AddMinutes(2));
        order.AllowedNextStatuses().ShouldBe([OrderStatus.OutForDelivery]);
        order.ChangeStatus(OrderStatus.OutForDelivery, Now.AddMinutes(20));
        order.ChangeStatus(OrderStatus.Completed, Now.AddMinutes(45), "Handed to customer");

        order.Status.ShouldBe(OrderStatus.Completed);
        order.PaymentStatus.ShouldBe(PaymentStatus.Paid);
        order.StatusHistory.Select(h => h.Status).ShouldBe(
        [
            OrderStatus.Placed, OrderStatus.Confirmed, OrderStatus.Preparing,
            OrderStatus.OutForDelivery, OrderStatus.Completed,
        ]);
        order.AllowedNextStatuses().ShouldBeEmpty();
    }

    [Fact]
    public void PickupOrder_GoesToReadyForPickup_NotOutForDelivery()
    {
        var order = PickupOrder();
        order.ChangeStatus(OrderStatus.Confirmed, Now);
        order.ChangeStatus(OrderStatus.Preparing, Now);

        Should.Throw<DomainException>(() => order.ChangeStatus(OrderStatus.OutForDelivery, Now));
        order.ChangeStatus(OrderStatus.ReadyForPickup, Now);
        order.Status.ShouldBe(OrderStatus.ReadyForPickup);
    }

    [Fact]
    public void CannotSkipStatuses() =>
        Should.Throw<DomainException>(() => DeliveryOrder().ChangeStatus(OrderStatus.Completed, Now));

    [Fact]
    public void Cancel_AllowedBeforePreparing_ButNotAfter()
    {
        var placed = DeliveryOrder();
        placed.CanBeCancelledByCustomer.ShouldBeTrue();
        placed.Cancel(Now, "Customer changed mind");
        placed.Status.ShouldBe(OrderStatus.Cancelled);
        placed.StatusHistory.Last().Note.ShouldBe("Customer changed mind");

        var preparing = DeliveryOrder();
        preparing.ChangeStatus(OrderStatus.Confirmed, Now);
        preparing.CanBeCancelledByCustomer.ShouldBeFalse();
        preparing.ChangeStatus(OrderStatus.Preparing, Now);
        Should.Throw<DomainException>(() => preparing.Cancel(Now));
    }

    [Fact]
    public void MarkAsPaid_NotAllowedOnCancelledOrder()
    {
        var order = DeliveryOrder();
        order.Cancel(Now);
        Should.Throw<DomainException>(order.MarkAsPaid);
    }

    [Fact]
    public void Contact_RequiresValidSingaporePhone() =>
        Should.Throw<DomainException>(() => new CustomerContact("Priya", "91234567", null));

    [Fact]
    public void DeliveryAddress_RequiresSixDigitPostalCode() =>
        Should.Throw<DomainException>(() => new DeliveryAddress("Blk 1 Test Rd", null, null, "1234"));
}
