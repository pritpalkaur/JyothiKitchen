using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Shouldly;

namespace FoodOrdering.Tests.Api;

/// <summary>Checkout against the seeded menu. Clock: Monday 13:00 SGT (open). Delivery S$5, free from S$60, minimum S$20.</summary>
public class CheckoutApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateHttpsClient();

    private async Task<JsonElement> GetJson(string url) => await _client.GetFromJsonAsync<JsonElement>(url);

    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();

    /// <summary>Butter Chicken with the default choice of every group that has one (spice Medium, regular portion).</summary>
    private async Task<(object Line, decimal UnitPrice)> ButterChickenAsync(int quantity = 1)
    {
        var dish = await GetJson("/api/v1/menu/butter-chicken");
        var choices = dish.GetProperty("optionGroups").EnumerateArray()
            .SelectMany(g => g.GetProperty("choices").EnumerateArray())
            .Where(c => c.GetProperty("isDefault").GetBoolean())
            .ToList();
        var unit = dish.GetProperty("price").GetDecimal() + choices.Sum(c => c.GetProperty("priceAdjustment").GetDecimal());
        return (new { menuItemSlug = "butter-chicken", quantity, optionChoiceIds = choices.Select(c => c.GetProperty("id").GetInt32()).ToArray() }, unit);
    }

    private async Task<object> TiffinDealAsync(int pickIndex = 0)
    {
        var deal = await GetJson("/api/v1/deals/south-indian-tiffin");
        return new
        {
            dealSlug = "south-indian-tiffin",
            quantity = 1,
            dealSelections = deal.GetProperty("slots").EnumerateArray().Select(s => new
            {
                slotId = s.GetProperty("id").GetInt32(),
                menuItemIds = Enumerable.Repeat(s.GetProperty("eligibleItems")[pickIndex].GetProperty("id").GetInt32(), s.GetProperty("quantity").GetInt32()).ToArray(),
            }).ToArray(),
        };
    }

    private static object Order(object[] items, string type = "Delivery", decimal expectedTotal = 0, object? contact = null, object? address = null) => new
    {
        orderType = type,
        items,
        contact = contact ?? new { name = "Priya Raman", phoneNumber = "9123 4567", email = "priya@example.com" },
        deliveryAddress = type == "Delivery" ? address ?? new { addressLine = "Blk 123 Ang Mo Kio Ave 3", unitNumber = "#05-123", buildingName = (string?)null, postalCode = "560123" } : null,
        paymentMethod = type == "Delivery" ? "CashOnDelivery" : "PayAtCounter",
        notes = "Ring the bell",
        expectedTotal,
    };

    private async Task<JsonElement> QuoteAsync(object[] items, string type = "Delivery")
    {
        var response = await _client.PostAsJsonAsync("/api/v1/orders/quote", new { orderType = type, items });
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await Json(response);
    }

    [Fact]
    public async Task Quote_PricesOptionsOnServer_AndAddsDeliveryFee()
    {
        var (line, unit) = await ButterChickenAsync(quantity: 2);

        var quote = await QuoteAsync([line]);

        quote.GetProperty("lines")[0].GetProperty("unitPrice").GetDecimal().ShouldBe(unit);
        quote.GetProperty("lines")[0].GetProperty("details").GetArrayLength().ShouldBeGreaterThan(0);
        quote.GetProperty("subtotal").GetDecimal().ShouldBe(unit * 2);
        quote.GetProperty("deliveryFee").GetDecimal().ShouldBe(5.00m);
        var total = quote.GetProperty("total").GetDecimal();
        total.ShouldBe(unit * 2 + 5m);
        quote.GetProperty("gstAmount").GetDecimal().ShouldBe(Math.Round(total * 9 / 109, 2, MidpointRounding.AwayFromZero));
        quote.GetProperty("canPlaceOrder").GetBoolean().ShouldBeTrue();
        quote.GetProperty("amountToFreeDelivery").GetDecimal().ShouldBe(60m - unit * 2);
    }

    [Fact]
    public async Task Quote_FreeDeliveryFromThreshold_AndPickupHasNoFee()
    {
        var (line, _) = await ButterChickenAsync(quantity: 5);

        var delivery = await QuoteAsync([line]);
        delivery.GetProperty("deliveryFee").GetDecimal().ShouldBe(0m);
        delivery.GetProperty("amountToFreeDelivery").ValueKind.ShouldBe(JsonValueKind.Null);

        var pickup = await QuoteAsync([line], "Pickup");
        pickup.GetProperty("deliveryFee").GetDecimal().ShouldBe(0m);
        pickup.GetProperty("estimatedMinutes").GetInt32().ShouldBe(20);
    }

    [Fact]
    public async Task Quote_BelowDeliveryMinimum_CannotOrder_ButPickupCan()
    {
        var naan = new { menuItemSlug = "garlic-naan", quantity = 1 };

        var delivery = await QuoteAsync([naan]);
        delivery.GetProperty("canPlaceOrder").GetBoolean().ShouldBeFalse();
        delivery.GetProperty("issues")[0].GetString()!.ShouldContain("at least S$20.00");

        (await QuoteAsync([naan], "Pickup")).GetProperty("canPlaceOrder").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task Quote_MissingRequiredOption_IsALineProblem()
    {
        var quote = await QuoteAsync([new { menuItemSlug = "butter-chicken", quantity = 1, optionChoiceIds = Array.Empty<int>() }], "Pickup");

        var line = quote.GetProperty("lines")[0];
        line.GetProperty("problem").GetString()!.ShouldContain("Choose a spice level");
        line.GetProperty("lineTotal").GetDecimal().ShouldBe(0m);
        quote.GetProperty("canPlaceOrder").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public async Task Quote_OptionFromAnotherDish_IsRejected()
    {
        var (line, _) = await ButterChickenAsync();
        var foreignChoice = (await GetJson("/api/v1/menu/butter-chicken")).GetProperty("optionGroups")[0].GetProperty("choices")[0].GetProperty("id").GetInt32();

        var quote = await QuoteAsync([line, new { menuItemSlug = "garlic-naan", quantity = 1, optionChoiceIds = new[] { foreignChoice } }], "Pickup");

        quote.GetProperty("lines")[0].GetProperty("problem").ValueKind.ShouldBe(JsonValueKind.Null);
        quote.GetProperty("lines")[1].GetProperty("problem").GetString()!.ShouldContain("no longer offered");
    }

    [Fact]
    public async Task Quote_SoldOutDish_IsALineProblem()
    {
        var admin = await factory.CreateAdminClientAsync();
        var categories = await admin.GetFromJsonAsync<JsonElement>("/api/v1/admin/categories");
        var created = await Json(await admin.PostAsJsonAsync("/api/v1/admin/menu-items", new
        {
            name = "Checkout Sold Out Dish", description = (string?)null,
            categoryId = categories[0].GetProperty("id").GetInt32(), price = 6m, isVegetarian = true, isVegan = false,
            spiceLevel = "None", isAvailable = false, isFeatured = false, displayOrder = 0, optionGroupIds = Array.Empty<int>(),
        }));

        var quote = await QuoteAsync([new { menuItemSlug = created.GetProperty("slug").GetString(), quantity = 1 }], "Pickup");

        quote.GetProperty("lines")[0].GetProperty("problem").GetString()!.ShouldContain("sold out");
    }

    [Fact]
    public async Task Quote_Deal_UsesDealPrice_AndChecksSlots()
    {
        var deal = await GetJson("/api/v1/deals/south-indian-tiffin");
        var dealPrice = (await GetJson("/api/v1/deals")).EnumerateArray()
            .Single(d => d.GetProperty("slug").GetString() == "south-indian-tiffin").GetProperty("price").GetDecimal();

        var quote = await QuoteAsync([await TiffinDealAsync()], "Pickup");
        var line = quote.GetProperty("lines")[0];
        line.GetProperty("unitPrice").GetDecimal().ShouldBe(dealPrice);
        line.GetProperty("details").GetArrayLength().ShouldBe(deal.GetProperty("slots").GetArrayLength());

        // A dish from outside the slot is refused.
        var bad = new
        {
            dealSlug = "south-indian-tiffin",
            quantity = 1,
            dealSelections = deal.GetProperty("slots").EnumerateArray()
                .Select(s => new { slotId = s.GetProperty("id").GetInt32(), menuItemIds = new[] { 999999 } }).ToArray(),
        };
        (await QuoteAsync([bad], "Pickup")).GetProperty("lines")[0].GetProperty("problem").GetString()!.ShouldContain("isn't part of");
    }

    [Fact]
    public async Task Quote_MalformedCart_Returns400()
    {
        var empty = await _client.PostAsJsonAsync("/api/v1/orders/quote", new { orderType = "Delivery", items = Array.Empty<object>() });
        empty.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var both = await _client.PostAsJsonAsync("/api/v1/orders/quote", new
        {
            orderType = "Delivery",
            items = new[] { new { menuItemSlug = "garlic-naan", dealSlug = "solo-feast", quantity = 1 } },
        });
        both.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        var tooMany = await _client.PostAsJsonAsync("/api/v1/orders/quote", new
        {
            orderType = "Pickup",
            items = new[] { new { menuItemSlug = "garlic-naan", quantity = 21 } },
        });
        tooMany.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PlaceOrder_CreatesOrder_WithServerPrices_AndConfirmationLink()
    {
        var (line, _) = await ButterChickenAsync(quantity: 2);
        var items = new[] { line, await TiffinDealAsync() };
        var quote = await QuoteAsync(items);

        var response = await _client.PostAsJsonAsync("/api/v1/orders", Order(items, expectedTotal: quote.GetProperty("total").GetDecimal()));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var order = await Json(response);
        order.GetProperty("orderNumber").GetString()!.ShouldMatch("^JK-[A-Z0-9]{6}$");
        order.GetProperty("status").GetString().ShouldBe("Placed");
        order.GetProperty("total").GetDecimal().ShouldBe(quote.GetProperty("total").GetDecimal());
        order.GetProperty("maskedPhone").GetString().ShouldBe("•••• 4567");
        order.GetProperty("items").GetArrayLength().ShouldBe(2);
        order.GetProperty("deliveryAddress").GetProperty("postalCode").GetString().ShouldBe("560123");
        order.GetProperty("estimatedReadyAtUtc").GetDateTime()
            .ShouldBe(order.GetProperty("placedAtUtc").GetDateTime().AddMinutes(45));

        // The confirmation link works and the admin sees the order with the full phone number.
        var publicId = order.GetProperty("publicId").GetGuid();
        response.Headers.Location!.ToString().ShouldEndWith($"/api/v1/orders/{publicId}");
        (await GetJson($"/api/v1/orders/{publicId}")).GetProperty("orderNumber").GetString().ShouldBe(order.GetProperty("orderNumber").GetString());

        var admin = await factory.CreateAdminClientAsync();
        var list = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/admin/orders?search={order.GetProperty("orderNumber").GetString()}");
        list.GetProperty("items")[0].GetProperty("customerPhone").GetString().ShouldBe("+6591234567");
    }

    [Fact]
    public async Task PlaceOrder_Pickup_PaidAtCounter()
    {
        var naan = new { menuItemSlug = "garlic-naan", quantity = 2 };
        var quote = await QuoteAsync([naan], "Pickup");

        var response = await _client.PostAsJsonAsync("/api/v1/orders", Order([naan], "Pickup", quote.GetProperty("total").GetDecimal()));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var order = await Json(response);
        order.GetProperty("paymentMethod").GetString().ShouldBe("PayAtCounter");
        order.GetProperty("deliveryAddress").ValueKind.ShouldBe(JsonValueKind.Null);
        order.GetProperty("deliveryFee").GetDecimal().ShouldBe(0m);
    }

    [Fact]
    public async Task PlaceOrder_TotalChanged_Returns409()
    {
        var (line, _) = await ButterChickenAsync(quantity: 2);

        var response = await _client.PostAsJsonAsync("/api/v1/orders", Order([line], expectedTotal: 1.00m));

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await Json(response)).GetProperty("code").GetString().ShouldBe("price_changed");
    }

    [Fact]
    public async Task PlaceOrder_BelowMinimum_Returns422()
    {
        var naan = new { menuItemSlug = "garlic-naan", quantity = 1 };

        var response = await _client.PostAsJsonAsync("/api/v1/orders", Order([naan], expectedTotal: 0));

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await Json(response)).GetProperty("code").GetString().ShouldBe("order_not_placeable");
    }

    [Fact]
    public async Task PlaceOrder_InvalidContactAndAddress_Returns400WithFieldErrors()
    {
        var (line, _) = await ButterChickenAsync(quantity: 2);

        var response = await _client.PostAsJsonAsync("/api/v1/orders", Order([line], expectedTotal: 0,
            contact: new { name = "", phoneNumber = "12345", email = "nope" },
            address: new { addressLine = "", unitNumber = (string?)null, buildingName = (string?)null, postalCode = "12" }));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var errors = (await Json(response)).GetProperty("errors");
        foreach (var field in new[] { "contact.name", "contact.phoneNumber", "contact.email", "deliveryAddress.addressLine", "deliveryAddress.postalCode" })
            errors.TryGetProperty(field, out _).ShouldBeTrue(field);
    }

    [Fact]
    public async Task PlaceOrder_WrongPaymentMethodForType_Returns400()
    {
        var naan = new { menuItemSlug = "garlic-naan", quantity = 2 };

        var response = await _client.PostAsJsonAsync("/api/v1/orders", new
        {
            orderType = "Pickup",
            items = new[] { naan },
            contact = new { name = "Dan", phoneNumber = "81234567", email = (string?)null },
            deliveryAddress = (object?)null,
            paymentMethod = "CashOnDelivery",
            notes = (string?)null,
            expectedTotal = 0,
        });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await Json(response)).GetProperty("errors").TryGetProperty("paymentMethod", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task PlaceOrder_WhenStoreClosed_IsRefused()
    {
        using var lateFactory = new ApiFactory();
        var client = lateFactory.CreateHttpsClient();
        lateFactory.Clock.Advance(TimeSpan.FromHours(10)); // 23:00 SGT, after closing
        var naan = new { menuItemSlug = "garlic-naan", quantity = 2 };

        var quote = await (await client.PostAsJsonAsync("/api/v1/orders/quote", new { orderType = "Pickup", items = new[] { naan } })).Content.ReadFromJsonAsync<JsonElement>();
        quote.GetProperty("canPlaceOrder").GetBoolean().ShouldBeFalse();
        quote.GetProperty("issues")[0].GetString()!.ShouldContain("closed");

        var response = await client.PostAsJsonAsync("/api/v1/orders", Order([naan], "Pickup", quote.GetProperty("total").GetDecimal()));
        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task GetOrder_Unknown_Returns404()
    {
        var response = await _client.GetAsync($"/api/v1/orders/{Guid.NewGuid()}");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await Json(response)).GetProperty("code").GetString().ShouldBe("order_not_found");
    }
}
