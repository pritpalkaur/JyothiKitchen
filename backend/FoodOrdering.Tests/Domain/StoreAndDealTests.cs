using FoodOrdering.Domain.Catalog;
using FoodOrdering.Domain.Store;
using Shouldly;

namespace FoodOrdering.Tests.Domain;

public class StoreSettingsTests
{
    private static StoreSettings Store() => new()
    {
        DeliveryFee = 5m,
        FreeDeliveryThreshold = 60m,
        OpeningHours =
        [
            new OpeningHours { DayOfWeek = DayOfWeek.Monday, OpensAt = new(11, 0), ClosesAt = new(22, 0) },
            new OpeningHours { DayOfWeek = DayOfWeek.Tuesday, IsClosed = true },
        ],
    };

    [Theory]
    [InlineData(59.99, 5)]
    [InlineData(60, 0)]
    [InlineData(120, 0)]
    public void DeliveryFee_IsWaivedAtThreshold(decimal subtotal, decimal expected) =>
        Store().CalculateDeliveryFee(subtotal).ShouldBe(expected);

    [Fact]
    public void DeliveryFee_AlwaysChargedWhenNoThreshold() =>
        new StoreSettings { DeliveryFee = 5m }.CalculateDeliveryFee(500m).ShouldBe(5m);

    [Theory]
    [InlineData("2026-12-07 10:59", false)] // Monday before opening
    [InlineData("2026-12-07 11:00", true)]
    [InlineData("2026-12-07 21:59", true)]
    [InlineData("2026-12-07 22:00", false)] // closing time is exclusive
    [InlineData("2026-12-08 13:00", false)] // Tuesday closed
    [InlineData("2026-12-09 13:00", false)] // Wednesday has no hours configured
    public void IsOpenAt(string localTime, bool expected) =>
        Store().IsOpenAt(DateTime.Parse(localTime)).ShouldBe(expected);

    [Fact]
    public void IsOpenAt_FalseWhenNotAcceptingOrders()
    {
        var store = Store();
        store.IsAcceptingOrders = false;
        store.IsOpenAt(new DateTime(2026, 12, 7, 13, 0, 0)).ShouldBeFalse();
    }
}

public class DealTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void IsAvailableAt_RespectsActiveFlagAndValidityWindow()
    {
        new Deal { IsActive = true }.IsAvailableAt(Now).ShouldBeTrue();
        new Deal { IsActive = false }.IsAvailableAt(Now).ShouldBeFalse();
        new Deal { IsActive = true, ValidFromUtc = Now.AddDays(1) }.IsAvailableAt(Now).ShouldBeFalse();
        new Deal { IsActive = true, ValidToUtc = Now }.IsAvailableAt(Now).ShouldBeFalse();
        new Deal { IsActive = true, ValidFromUtc = Now.AddDays(-1), ValidToUtc = Now.AddDays(1) }.IsAvailableAt(Now).ShouldBeTrue();
    }
}
