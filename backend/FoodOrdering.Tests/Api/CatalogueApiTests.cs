using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Shouldly;

namespace FoodOrdering.Tests.Api;

public class CatalogueApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<JsonElement> GetJson(string url, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var response = await _client.GetAsync(url);
        response.StatusCode.ShouldBe(expected, url);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static List<string> Names(JsonElement array) =>
        array.EnumerateArray().Select(e => e.GetProperty("name").GetString()!).ToList();

    [Fact]
    public async Task Categories_InDisplayOrder_WithItemCounts()
    {
        var json = await GetJson("/api/v1/categories");

        json.GetArrayLength().ShouldBe(9);
        json[0].GetProperty("name").GetString().ShouldBe("Starters");
        json[0].GetProperty("slug").GetString().ShouldBe("starters");
        json[0].GetProperty("itemCount").GetInt32().ShouldBe(5);
        json.EnumerateArray().Last().GetProperty("name").GetString().ShouldBe("Drinks");
    }

    [Fact]
    public async Task Menu_ReturnsAllDishes_InMenuOrder()
    {
        var json = await GetJson("/api/v1/menu");

        json.GetArrayLength().ShouldBe(47);
        json[0].GetProperty("categorySlug").GetString().ShouldBe("starters");
        json[0].GetProperty("price").GetDecimal().ShouldBe(5.90m);
    }

    [Fact]
    public async Task Menu_FiltersByCategory()
    {
        var json = await GetJson("/api/v1/menu?category=biryani-rice");

        Names(json).ShouldBe(
        [
            "Hyderabadi Chicken Dum Biryani", "Mutton Biryani", "Vegetable Biryani",
            "Steamed Basmati Rice", "Jeera Rice",
        ]);
    }

    [Fact]
    public async Task Menu_VegetarianAndVeganFilters()
    {
        var veg = await GetJson("/api/v1/menu?vegetarian=true");
        veg.EnumerateArray().ShouldAllBe(e => e.GetProperty("isVegetarian").GetBoolean());
        Names(veg).ShouldNotContain("Butter Chicken");
        Names(veg).ShouldContain("Paneer Butter Masala");

        var vegan = await GetJson("/api/v1/menu?vegan=true");
        vegan.EnumerateArray().ShouldAllBe(e => e.GetProperty("isVegan").GetBoolean());
        vegan.GetArrayLength().ShouldBeLessThan(veg.GetArrayLength());
    }

    [Fact]
    public async Task Menu_MaxSpice_ComparesByHeatNotAlphabetically()
    {
        // "Hot" < "Medium" alphabetically; the filter must still exclude Hot dishes.
        var json = await GetJson("/api/v1/menu?maxSpice=Medium");

        var levels = json.EnumerateArray().Select(e => e.GetProperty("spiceLevel").GetString()).Distinct().ToList();
        levels.ShouldNotContain("Hot");
        levels.ShouldContain("Medium");
        levels.ShouldContain("None");
        Names(json).ShouldNotContain("Chicken 65");
    }

    [Fact]
    public async Task Menu_Search_IsCaseInsensitive_AndMatchesDescriptions()
    {
        Names(await GetJson("/api/v1/menu?search=PANEER"))
            .ShouldBe(["Paneer Tikka", "Paneer Butter Masala", "Palak Paneer"], ignoreOrder: true);

        // "coconut" only appears in descriptions
        Names(await GetJson("/api/v1/menu?search=coconut")).ShouldContain("Goan Fish Curry");
    }

    [Fact]
    public async Task Menu_CombinesFilters()
    {
        var json = await GetJson("/api/v1/menu?category=vegetarian-curries&maxSpice=Mild&featured=true");

        Names(json).ShouldBe(["Paneer Butter Masala"]);
    }

    [Fact]
    public async Task Menu_InvalidFilters_Return400()
    {
        var response = await _client.GetAsync($"/api/v1/menu?search={new string('a', 51)}");
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var badEnum = await _client.GetAsync("/api/v1/menu?maxSpice=Volcanic");
        badEnum.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task MenuItem_IncludesOptionGroupsInOrder_WithChoices()
    {
        var json = await GetJson("/api/v1/menu/butter-chicken");

        json.GetProperty("name").GetString().ShouldBe("Butter Chicken");
        json.GetProperty("price").GetDecimal().ShouldBe(14.90m);
        var groups = json.GetProperty("optionGroups");
        Names(groups).ShouldBe(["Spice Level", "Portion Size", "Add Rice or Bread"]);

        var spice = groups[0];
        spice.GetProperty("selectionType").GetString().ShouldBe("Single");
        spice.GetProperty("isRequired").GetBoolean().ShouldBeTrue();
        Names(spice.GetProperty("choices")).ShouldBe(["Mild", "Medium", "Hot", "Extra Hot"]);
        spice.GetProperty("choices")[1].GetProperty("isDefault").GetBoolean().ShouldBeTrue();

        var addOns = groups[2];
        addOns.GetProperty("isRequired").GetBoolean().ShouldBeFalse();
        addOns.GetProperty("maxSelections").GetInt32().ShouldBe(3);
        addOns.GetProperty("choices")[0].GetProperty("priceAdjustment").GetDecimal().ShouldBe(3.00m);
    }

    [Fact]
    public async Task MenuItem_Unknown_Returns404WithCode()
    {
        var json = await GetJson("/api/v1/menu/pizza-margherita", HttpStatusCode.NotFound);

        json.GetProperty("code").GetString().ShouldBe("menu_item_not_found");
    }

    [Fact]
    public async Task Deals_ListsAvailableDeals_WithIncludes()
    {
        var json = await GetJson("/api/v1/deals");

        Names(json).ShouldBe(["Solo Feast", "Curry Night for Two", "Family Feast", "South Indian Tiffin"]);
        json[1].GetProperty("price").GetDecimal().ShouldBe(39.90m);
        json[1].GetProperty("includes").EnumerateArray().Select(e => e.GetString())
            .ShouldBe(["Choose 2 curries", "Choose a biryani", "Choose 2 breads", "Choose 2 drinks"]);
    }

    [Fact]
    public async Task Deal_ShowsSlotsWithEligibleDishes()
    {
        var json = await GetJson("/api/v1/deals/south-indian-tiffin");

        var slots = json.GetProperty("slots");
        slots.GetArrayLength().ShouldBe(3);
        Names(slots[0].GetProperty("eligibleItems")).ShouldBe(["Plain Dosa", "Masala Dosa", "Mysore Masala Dosa"]);
        slots[0].GetProperty("eligibleItems")[0].GetProperty("hasOptions").GetBoolean().ShouldBeTrue();
        slots[0].GetProperty("quantity").GetInt32().ShouldBe(1);
    }

    [Fact]
    public async Task Deal_Unknown_Returns404()
    {
        var json = await GetJson("/api/v1/deals/free-lunch", HttpStatusCode.NotFound);

        json.GetProperty("code").GetString().ShouldBe("deal_not_found");
    }
}
