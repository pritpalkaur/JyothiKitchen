using FoodOrdering.Application.Catalogue;
using FoodOrdering.Application.Common.Interfaces;
using FoodOrdering.Domain.Catalog;
using FoodOrdering.Domain.Enums;
using Microsoft.Extensions.Time.Testing;
using Moq;
using Shouldly;

namespace FoodOrdering.Tests.Application;

public class CatalogueServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 5, 0, 0, TimeSpan.Zero);
    private readonly Mock<ICatalogueRepository> _repo = new();

    private CatalogueService Service() => new(_repo.Object, new FakeTimeProvider(Now));

    [Fact]
    public async Task GetMenuAsync_NormalisesQueryIntoFilter()
    {
        MenuItemFilter? captured = null;
        _repo.Setup(r => r.GetMenuItemsAsync(It.IsAny<MenuItemFilter>(), It.IsAny<CancellationToken>()))
            .Callback<MenuItemFilter, CancellationToken>((f, _) => captured = f)
            .ReturnsAsync([]);

        await Service().GetMenuAsync(new MenuQuery
        {
            Category = "  Biryani-Rice ", Search = "  ", Vegetarian = true, MaxSpice = SpiceLevel.Mild,
        });

        captured.ShouldBe(new MenuItemFilter("biryani-rice", VegetarianOnly: true, MaxSpice: SpiceLevel.Mild, Search: null));
    }

    [Fact]
    public async Task GetDealAsync_ExpiredDeal_IsNotFound()
    {
        _repo.Setup(r => r.GetDealBySlugAsync("old-deal", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Deal { Slug = "old-deal", IsActive = true, ValidToUtc = Now.UtcDateTime.AddDays(-1) });

        var result = await Service().GetDealAsync("old-deal");

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("deal_not_found");
    }

    [Fact]
    public async Task GetMenuItemAsync_LooksUpSlugCaseInsensitively()
    {
        _repo.Setup(r => r.GetMenuItemBySlugAsync("butter-chicken", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MenuItem { Name = "Butter Chicken", Slug = "butter-chicken", Category = new Category { Name = "Curries" } });

        var result = await Service().GetMenuItemAsync("Butter-Chicken");

        result.IsSuccess.ShouldBeTrue();
        result.Value.OptionGroups.ShouldBeEmpty();
    }
}
