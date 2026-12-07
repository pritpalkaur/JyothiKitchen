using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Shouldly;

namespace FoodOrdering.Tests.Api;

public class AdminMenuApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    // Smallest valid PNG header + IHDR; enough for magic-byte detection.
    private static readonly byte[] PngBytes =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52,
        0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01, 0x08, 0x02, 0x00, 0x00, 0x00, 0x90, 0x77, 0x53, 0xDE,
    ];

    private static readonly byte[] JpegBytes = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01];

    private async Task<int> CategoryIdAsync(HttpClient client, string slug = "starters")
    {
        var categories = await client.GetFromJsonAsync<JsonElement>("/api/v1/admin/categories");
        return categories.EnumerateArray().First(c => c.GetProperty("slug").GetString() == slug).GetProperty("id").GetInt32();
    }

    private static object Dish(int categoryId, string name = "Test Samosa Chaat", decimal price = 7.50m,
        bool vegetarian = true, bool vegan = false, int[]? optionGroupIds = null) => new
    {
        name,
        description = "Crushed samosa with chutneys.",
        categoryId,
        price,
        isVegetarian = vegetarian,
        isVegan = vegan,
        spiceLevel = "Mild",
        isAvailable = true,
        isFeatured = false,
        displayOrder = 99,
        optionGroupIds = optionGroupIds ?? [],
    };

    private static async Task<JsonElement> Json(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    private static MultipartFormDataContent ImageForm(byte[] bytes, string fileName, string contentType)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return new MultipartFormDataContent { { file, "file", fileName } };
    }

    [Fact]
    public async Task CreateDish_GeneratesSlug_AndShowsOnPublicMenu()
    {
        var client = await factory.CreateAdminClientAsync();
        var categoryId = await CategoryIdAsync(client);

        var response = await client.PostAsJsonAsync("/api/v1/admin/menu-items", Dish(categoryId, "Samosa Chaat (Special)"));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        response.Headers.Location.ShouldNotBeNull();
        var dish = await Json(response);
        dish.GetProperty("slug").GetString().ShouldBe("samosa-chaat-special");
        dish.GetProperty("categoryName").GetString().ShouldBe("Starters");

        var publicDish = await client.GetFromJsonAsync<JsonElement>("/api/v1/menu/samosa-chaat-special");
        publicDish.GetProperty("price").GetDecimal().ShouldBe(7.50m);
    }

    [Fact]
    public async Task CreateDish_WithSameName_GetsUniqueSlug()
    {
        var client = await factory.CreateAdminClientAsync();
        var categoryId = await CategoryIdAsync(client);

        var first = await Json(await client.PostAsJsonAsync("/api/v1/admin/menu-items", Dish(categoryId, "Twin Dish")));
        var second = await Json(await client.PostAsJsonAsync("/api/v1/admin/menu-items", Dish(categoryId, "Twin Dish")));

        first.GetProperty("slug").GetString().ShouldBe("twin-dish");
        second.GetProperty("slug").GetString().ShouldBe("twin-dish-2");
    }

    [Fact]
    public async Task CreateDish_InvalidData_Returns400WithFieldErrors()
    {
        var client = await factory.CreateAdminClientAsync();
        var categoryId = await CategoryIdAsync(client);

        var response = await client.PostAsJsonAsync("/api/v1/admin/menu-items",
            Dish(categoryId, name: "", price: 7.555m, vegetarian: false, vegan: true));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var errors = (await Json(response)).GetProperty("errors");
        errors.TryGetProperty("name", out _).ShouldBeTrue();
        errors.TryGetProperty("price", out _).ShouldBeTrue();
        errors.TryGetProperty("isVegetarian", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task CreateDish_UnknownCategory_Returns400()
    {
        var client = await factory.CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync("/api/v1/admin/menu-items", Dish(categoryId: 9999));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await Json(response)).GetProperty("code").GetString().ShouldBe("category_not_found");
    }

    [Fact]
    public async Task UpdateDish_ChangesDetailsAndOptionGroups_KeepsSlug()
    {
        var client = await factory.CreateAdminClientAsync();
        var categoryId = await CategoryIdAsync(client);
        var groups = await client.GetFromJsonAsync<JsonElement>("/api/v1/admin/option-groups");
        var groupIds = groups.EnumerateArray().Select(g => g.GetProperty("id").GetInt32()).Take(2).ToArray();
        var created = await Json(await client.PostAsJsonAsync("/api/v1/admin/menu-items", Dish(categoryId, "Editable Dish", optionGroupIds: [groupIds[0]])));
        var id = created.GetProperty("id").GetInt32();

        var response = await client.PutAsJsonAsync($"/api/v1/admin/menu-items/{id}",
            Dish(categoryId, "Renamed Dish", price: 9.90m, optionGroupIds: [groupIds[1], groupIds[0]]));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var updated = await Json(response);
        updated.GetProperty("name").GetString().ShouldBe("Renamed Dish");
        updated.GetProperty("slug").GetString().ShouldBe("editable-dish");
        updated.GetProperty("price").GetDecimal().ShouldBe(9.90m);
        updated.GetProperty("optionGroupIds").EnumerateArray().Select(e => e.GetInt32()).ShouldBe([groupIds[1], groupIds[0]]);
        updated.GetProperty("updatedAtUtc").ValueKind.ShouldNotBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task UpdateDish_Unknown_Returns404()
    {
        var client = await factory.CreateAdminClientAsync();
        var categoryId = await CategoryIdAsync(client);

        var response = await client.PutAsJsonAsync("/api/v1/admin/menu-items/99999", Dish(categoryId));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SetAvailability_MarksDishSoldOut()
    {
        var client = await factory.CreateAdminClientAsync();
        var categoryId = await CategoryIdAsync(client);
        var id = (await Json(await client.PostAsJsonAsync("/api/v1/admin/menu-items", Dish(categoryId, "Sell Out Dish")))).GetProperty("id").GetInt32();

        var response = await client.PatchAsJsonAsync($"/api/v1/admin/menu-items/{id}/availability", new { isAvailable = false });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await client.GetFromJsonAsync<JsonElement>("/api/v1/menu/sell-out-dish")).GetProperty("isAvailable").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public async Task AdminList_IncludesUnavailableDishes_AndSearches()
    {
        var client = await factory.CreateAdminClientAsync();

        var all = await client.GetFromJsonAsync<JsonElement>("/api/v1/admin/menu-items");
        all.GetArrayLength().ShouldBeGreaterThanOrEqualTo(47);

        var search = await client.GetFromJsonAsync<JsonElement>("/api/v1/admin/menu-items?search=paneer");
        search.EnumerateArray().ShouldAllBe(d => d.GetProperty("name").GetString()!.Contains("Paneer"));
    }

    [Fact]
    public async Task UploadImage_SavesFile_ServesIt_AndReplacingDeletesOldFile()
    {
        var client = await factory.CreateAdminClientAsync();
        var categoryId = await CategoryIdAsync(client);
        var id = (await Json(await client.PostAsJsonAsync("/api/v1/admin/menu-items", Dish(categoryId, "Photo Dish")))).GetProperty("id").GetInt32();

        // The file name and content type lie; the bytes decide (PNG).
        var first = await client.PostAsync($"/api/v1/admin/menu-items/{id}/image", ImageForm(PngBytes, "evil.exe", "application/octet-stream"));
        first.StatusCode.ShouldBe(HttpStatusCode.OK);
        var firstUrl = (await Json(first)).GetProperty("imageUrl").GetString()!;
        firstUrl.ShouldStartWith("/uploads/menu/");
        firstUrl.ShouldEndWith(".png");

        var served = await client.GetAsync(firstUrl);
        served.StatusCode.ShouldBe(HttpStatusCode.OK);
        served.Content.Headers.ContentType!.MediaType.ShouldBe("image/png");
        served.Headers.GetValues("X-Content-Type-Options").ShouldContain("nosniff");

        var second = await client.PostAsync($"/api/v1/admin/menu-items/{id}/image", ImageForm(JpegBytes, "photo.jpg", "image/jpeg"));
        var secondUrl = (await Json(second)).GetProperty("imageUrl").GetString()!;
        secondUrl.ShouldEndWith(".jpg");
        (await client.GetAsync(firstUrl)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var removed = await client.DeleteAsync($"/api/v1/admin/menu-items/{id}/image");
        (await Json(removed)).GetProperty("imageUrl").ValueKind.ShouldBe(JsonValueKind.Null);
        (await client.GetAsync(secondUrl)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UploadImage_NotAnImage_Returns400()
    {
        var client = await factory.CreateAdminClientAsync();
        var categoryId = await CategoryIdAsync(client);
        var id = (await Json(await client.PostAsJsonAsync("/api/v1/admin/menu-items", Dish(categoryId, "Bad Photo Dish")))).GetProperty("id").GetInt32();

        var response = await client.PostAsync($"/api/v1/admin/menu-items/{id}/image",
            ImageForm("<svg onload=alert(1)>"u8.ToArray(), "pic.png", "image/png"));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await Json(response)).GetProperty("code").GetString().ShouldBe("image_unsupported");
    }

    [Fact]
    public async Task UploadImage_TooLarge_IsRejected()
    {
        var client = await factory.CreateAdminClientAsync();
        var categoryId = await CategoryIdAsync(client);
        var id = (await Json(await client.PostAsJsonAsync("/api/v1/admin/menu-items", Dish(categoryId, "Huge Photo Dish")))).GetProperty("id").GetInt32();
        var big = new byte[3 * 1024 * 1024];
        PngBytes.CopyTo(big, 0);

        var response = await client.PostAsync($"/api/v1/admin/menu-items/{id}/image", ImageForm(big, "big.png", "image/png"));

        ((int)response.StatusCode).ShouldBeOneOf(400, 413);
    }
}
