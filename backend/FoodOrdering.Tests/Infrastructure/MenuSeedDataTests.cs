using FoodOrdering.Domain.Common;
using FoodOrdering.Domain.Enums;
using FoodOrdering.Infrastructure.Persistence.Seed;
using Shouldly;

namespace FoodOrdering.Tests.Infrastructure;

/// <summary>Guards the seed menu against data mistakes that would break ordering.</summary>
public class MenuSeedDataTests
{
    private readonly MenuSeedData.Catalogue _catalogue = MenuSeedData.BuildCatalogue();

    private IEnumerable<FoodOrdering.Domain.Catalog.MenuItem> Items => _catalogue.Categories.SelectMany(c => c.MenuItems);

    [Fact]
    public void Slugs_AreUnique()
    {
        Items.Select(i => i.Slug).ShouldBeUnique();
        _catalogue.Categories.Select(c => c.Slug).ShouldBeUnique();
        _catalogue.Deals.Select(d => d.Slug).ShouldBeUnique();
    }

    [Fact]
    public void EveryCategory_HasItems_AndPricesArePositiveCents()
    {
        _catalogue.Categories.ShouldAllBe(c => c.MenuItems.Count > 0);
        Items.ShouldAllBe(i => i.Price > 0 && i.Price == Money.Round(i.Price));
    }

    [Fact]
    public void VeganItems_AreAlsoVegetarian() =>
        Items.Where(i => i.IsVegan).ShouldAllBe(i => i.IsVegetarian);

    [Fact]
    public void OptionGroups_AreConsistent()
    {
        foreach (var g in _catalogue.OptionGroups)
        {
            g.MaxSelections.ShouldBeGreaterThanOrEqualTo(Math.Max(1, g.MinSelections), g.Name);
            g.Choices.Count.ShouldBeGreaterThanOrEqualTo(g.MaxSelections, g.Name);
            if (g.SelectionType == SelectionType.Single)
            {
                g.MaxSelections.ShouldBe(1, g.Name);
                g.Choices.Count(c => c.IsDefault).ShouldBeLessThanOrEqualTo(1, g.Name);
            }
        }
    }

    [Fact]
    public void Deals_HaveSlotsWithEligibleItems_AndOfferASaving()
    {
        _catalogue.Deals.ShouldNotBeEmpty();
        foreach (var deal in _catalogue.Deals)
        {
            deal.Slots.ShouldNotBeEmpty(deal.Name);
            deal.Slots.ShouldAllBe(s => s.EligibleItems.Count > 0 && s.Quantity >= 1);

            // Even picking the cheapest item in every slot, the deal should not cost more than à la carte.
            var cheapestALaCarte = deal.Slots.Sum(s => s.EligibleItems.Min(i => i.Price) * s.Quantity);
            deal.Price.ShouldBeLessThanOrEqualTo(cheapestALaCarte, deal.Name);
        }
    }

    [Fact]
    public void StoreSettings_AreValid()
    {
        var store = MenuSeedData.BuildStoreSettings();
        store.GstRate.ShouldBe(0.09m);
        SingaporeFormats.IsValidPhoneNumber(store.PhoneNumber).ShouldBeTrue();
        SingaporeFormats.IsValidPostalCode(store.PostalCode).ShouldBeTrue();
        store.OpeningHours.Select(h => h.DayOfWeek).ShouldBe(Enum.GetValues<DayOfWeek>(), ignoreOrder: true);
    }
}
