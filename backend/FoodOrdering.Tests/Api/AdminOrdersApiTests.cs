using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Shouldly;

namespace FoodOrdering.Tests.Api;

/// <summary>Runs against the six sample orders seeded when Seed:SampleOrders is on.</summary>
public class AdminOrdersApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task List_ReturnsOrdersNewestFirst_WithPaging()
    {
        var client = await factory.CreateAdminClientAsync();

        var page = await client.GetFromJsonAsync<JsonElement>("/api/v1/admin/orders?pageSize=4");

        page.GetProperty("totalCount").GetInt32().ShouldBe(6);
        page.GetProperty("totalPages").GetInt32().ShouldBe(2);
        var items = page.GetProperty("items");
        items.GetArrayLength().ShouldBe(4);
        items[0].GetProperty("orderNumber").GetString().ShouldBe("JK-1001");
        items[0].GetProperty("status").GetString().ShouldBe("Placed");
        var placed = items.EnumerateArray().Select(i => i.GetProperty("placedAtUtc").GetDateTime()).ToList();
        placed.ShouldBe(placed.OrderByDescending(p => p).ToList());

        var page2 = await client.GetFromJsonAsync<JsonElement>("/api/v1/admin/orders?pageSize=4&page=2");
        page2.GetProperty("items").GetArrayLength().ShouldBe(2);
    }

    [Fact]
    public async Task List_FiltersByStatusTypeAndSearch()
    {
        var client = await factory.CreateAdminClientAsync();

        var cancelled = await client.GetFromJsonAsync<JsonElement>("/api/v1/admin/orders?status=Cancelled");
        cancelled.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("customerName").GetString()).ShouldBe(["Mei Chen"]);

        var pickup = await client.GetFromJsonAsync<JsonElement>("/api/v1/admin/orders?orderType=Pickup");
        pickup.GetProperty("totalCount").GetInt32().ShouldBe(2);

        var byPhone = await client.GetFromJsonAsync<JsonElement>("/api/v1/admin/orders?search=8123%204567");
        byPhone.GetProperty("items")[0].GetProperty("customerName").GetString().ShouldBe("Daniel Tan");

        var byName = await client.GetFromJsonAsync<JsonElement>("/api/v1/admin/orders?search=priya");
        byName.GetProperty("items")[0].GetProperty("orderNumber").GetString().ShouldBe("JK-1001");
    }

    [Fact]
    public async Task List_FiltersBySingaporeDate()
    {
        var client = await factory.CreateAdminClientAsync();

        // Clock: 2026-12-07 13:00 SGT. Four orders today, two yesterday.
        var today = await client.GetFromJsonAsync<JsonElement>("/api/v1/admin/orders?from=2026-12-07&to=2026-12-07");
        today.GetProperty("totalCount").GetInt32().ShouldBe(4);

        var yesterday = await client.GetFromJsonAsync<JsonElement>("/api/v1/admin/orders?from=2026-12-06&to=2026-12-06");
        yesterday.GetProperty("totalCount").GetInt32().ShouldBe(2);
    }

    [Fact]
    public async Task List_InvalidQuery_Returns400()
    {
        var client = await factory.CreateAdminClientAsync();

        (await client.GetAsync("/api/v1/admin/orders?pageSize=500")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await client.GetAsync("/api/v1/admin/orders?from=2026-12-07&to=2026-12-01")).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Detail_IncludesItemsOptionsAddressAndTimeline()
    {
        var client = await factory.CreateAdminClientAsync();
        var list = await client.GetFromJsonAsync<JsonElement>("/api/v1/admin/orders?status=Completed");
        var id = list.GetProperty("items")[0].GetProperty("id").GetInt32();

        var order = await client.GetFromJsonAsync<JsonElement>($"/api/v1/admin/orders/{id}");

        order.GetProperty("customerName").GetString().ShouldBe("Rajesh Kumar");
        order.GetProperty("deliveryAddress").GetProperty("postalCode").GetString().ShouldBe("560123");
        var items = order.GetProperty("items");
        items.GetArrayLength().ShouldBe(4);
        var deal = items.EnumerateArray().Single(i => i.GetProperty("isDeal").GetBoolean());
        deal.GetProperty("options")[0].GetProperty("groupName").GetString().ShouldBe("Choose your curry");
        order.GetProperty("statusHistory").EnumerateArray().Select(h => h.GetProperty("status").GetString())
            .ShouldBe(["Placed", "Confirmed", "Preparing", "OutForDelivery", "Completed"]);
        order.GetProperty("paymentStatus").GetString().ShouldBe("Paid");

        var total = order.GetProperty("total").GetDecimal();
        total.ShouldBe(order.GetProperty("subtotal").GetDecimal() + order.GetProperty("deliveryFee").GetDecimal());
    }

    [Fact]
    public async Task Detail_Unknown_Returns404()
    {
        var client = await factory.CreateAdminClientAsync();

        var response = await client.GetAsync("/api/v1/admin/orders/99999");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString().ShouldBe("order_not_found");
    }
}
