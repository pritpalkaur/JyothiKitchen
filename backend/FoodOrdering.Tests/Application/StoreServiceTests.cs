using FoodOrdering.Application.Common.Interfaces;
using FoodOrdering.Application.Store;
using FoodOrdering.Domain.Store;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Shouldly;

namespace FoodOrdering.Tests.Application;

public class StoreServiceTests
{
    private static StoreSettings Settings() => new()
    {
        StoreName = "Jyothi Kitchen",
        DeliveryFee = 5m,
        OpeningHours = Enum.GetValues<DayOfWeek>()
            .Select(d => new OpeningHours { DayOfWeek = d, OpensAt = new(11, 0), ClosesAt = new(22, 0) })
            .ToList(),
    };

    private static StoreService CreateService(StoreSettings? settings, DateTimeOffset utcNow)
    {
        var repo = new Mock<IStoreSettingsRepository>();
        repo.Setup(r => r.GetAsync(false, It.IsAny<CancellationToken>())).ReturnsAsync(settings);
        return new StoreService(repo.Object, new FakeTimeProvider(utcNow));
    }

    [Theory]
    [InlineData("2026-12-07T05:00:00Z", true)]  // 13:00 SGT
    [InlineData("2026-12-07T02:59:00Z", false)] // 10:59 SGT
    [InlineData("2026-12-07T14:00:00Z", false)] // 22:00 SGT
    public async Task GetAsync_ComputesIsOpenNow_InSingaporeTime(string utc, bool expectedOpen)
    {
        var result = await CreateService(Settings(), DateTimeOffset.Parse(utc)).GetAsync();

        result.IsSuccess.ShouldBeTrue();
        result.Value.IsOpenNow.ShouldBe(expectedOpen);
        result.Value.PricesIncludeGst.ShouldBeTrue();
    }

    [Fact]
    public async Task GetAsync_ListsOpeningHoursMondayFirst()
    {
        var result = await CreateService(Settings(), DateTimeOffset.UtcNow).GetAsync();

        result.Value.OpeningHours.First().DayOfWeek.ShouldBe(DayOfWeek.Monday);
        result.Value.OpeningHours.Last().DayOfWeek.ShouldBe(DayOfWeek.Sunday);
        result.Value.OpeningHours.First().OpensAt.ShouldBe("11:00");
    }

    [Fact]
    public async Task GetAsync_ReturnsNotFound_WhenNotConfigured()
    {
        var result = await CreateService(null, DateTimeOffset.UtcNow).GetAsync();

        result.Error.ShouldBe(StoreErrors.NotConfigured);
    }
}
