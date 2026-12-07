using FoodOrdering.Domain.Common;
using FoodOrdering.Domain.Ordering;
using Shouldly;

namespace FoodOrdering.Tests.Domain;

public class OrderItemTests
{
    [Fact]
    public void UnitPrice_IncludesOptionAdjustments_AndLineTotalMultipliesByQuantity()
    {
        var item = OrderItem.ForMenuItem(1, "Butter Chicken", 14.90m, 2,
        [
            new OrderItemOption("Spice Level", "Hot", 0m),
            new OrderItemOption("Portion Size", "Large", 4.00m),
            new OrderItemOption("Add Rice or Bread", "Garlic Naan", 3.50m),
        ]);

        item.UnitPrice.ShouldBe(22.40m);
        item.LineTotal.ShouldBe(44.80m);
        item.Options.Count.ShouldBe(3);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(OrderItem.MaxQuantity + 1)]
    public void InvalidQuantity_Throws(int qty) =>
        Should.Throw<DomainException>(() => OrderItem.ForMenuItem(1, "Naan", 3m, qty));

    [Fact]
    public void NegativePrice_Throws() =>
        Should.Throw<DomainException>(() => OrderItem.ForMenuItem(1, "Naan", -1m, 1));

    [Fact]
    public void Deal_RecordsDealIdAndSelections()
    {
        var item = OrderItem.ForDeal(7, "Solo Feast", 16.90m, 1,
            [new OrderItemOption("Choose your curry", "Butter Chicken", 0m)]);

        item.DealId.ShouldBe(7);
        item.MenuItemId.ShouldBeNull();
        item.LineTotal.ShouldBe(16.90m);
    }
}
