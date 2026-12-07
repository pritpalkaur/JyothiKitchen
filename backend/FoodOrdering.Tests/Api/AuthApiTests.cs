using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FoodOrdering.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace FoodOrdering.Tests.Api;

public class AuthApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static object Credentials(string email = ApiFactory.AdminEmail, string password = ApiFactory.AdminPassword) =>
        new { email, password };

    private static async Task<string?> Code(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    private static string? RefreshCookie(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var values)
            ? values.FirstOrDefault(v => v.StartsWith("jk_refresh=", StringComparison.Ordinal))
            : null;

    [Fact]
    public async Task Login_ReturnsAccessToken_AndHttpOnlyRefreshCookie()
    {
        var client = factory.CreateHttpsClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", Credentials());

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("accessToken").GetString().ShouldNotBeNullOrEmpty();
        json.GetProperty("user").GetProperty("email").GetString().ShouldBe(ApiFactory.AdminEmail);
        json.GetProperty("user").GetProperty("roles").EnumerateArray().Select(r => r.GetString()).ShouldBe(["Admin"]);

        var cookie = RefreshCookie(response);
        cookie.ShouldNotBeNull();
        cookie.ShouldContain("httponly", Case.Insensitive);
        cookie.ShouldContain("secure", Case.Insensitive);
        cookie.ShouldContain("samesite=strict", Case.Insensitive);
        cookie.ShouldContain("path=/api/v1/auth", Case.Insensitive);
        json.ToString().ShouldNotContain("refreshToken");
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        var response = await factory.CreateHttpsClient().PostAsJsonAsync("/api/v1/auth/login", Credentials(password: "wrong-password-1"));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await Code(response)).ShouldBe("invalid_credentials");
    }

    [Fact]
    public async Task Login_UnknownEmail_Returns401_SameAsWrongPassword()
    {
        var response = await factory.CreateHttpsClient().PostAsJsonAsync("/api/v1/auth/login", Credentials(email: "nobody@example.com"));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await Code(response)).ShouldBe("invalid_credentials");
    }

    [Fact]
    public async Task Login_InvalidBody_Returns400()
    {
        var response = await factory.CreateHttpsClient().PostAsJsonAsync("/api/v1/auth/login", new { email = "not-an-email", password = "" });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await Code(response)).ShouldBe("validation_failed");
    }

    [Fact]
    public async Task Login_LocksOutAfterFiveFailures()
    {
        const string email = "lockout@test.jyothikitchen.sg";
        await CreateUserAsync(email, "Lockout-Pass-123", role: null);
        var client = factory.CreateHttpsClient();

        for (var i = 0; i < 5; i++)
            await client.PostAsJsonAsync("/api/v1/auth/login", Credentials(email, "wrong-password-1"));

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", Credentials(email, "Lockout-Pass-123"));
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await Code(response)).ShouldBe("account_locked");
    }

    [Fact]
    public async Task Refresh_RotatesToken_AndReusingOldTokenRevokesEverything()
    {
        var client = factory.CreateHttpsClient();
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", Credentials());
        var firstCookie = RefreshCookie(login)!.Split(';')[0]; // "jk_refresh=…"

        var refreshed = await client.PostAsync("/api/v1/auth/refresh", null);
        refreshed.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await refreshed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString().ShouldNotBeNullOrEmpty();
        var secondCookie = RefreshCookie(refreshed)!.Split(';')[0];
        secondCookie.ShouldNotBe(firstCookie);

        // An attacker replays the first (now rotated-out) token…
        var attacker = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
        var replay = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        replay.Headers.Add("Cookie", firstCookie);
        var replayResponse = await attacker.SendAsync(replay);
        replayResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        // …which also ends the legitimate session.
        var legit = await client.PostAsync("/api/v1/auth/refresh", null);
        legit.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await Code(legit)).ShouldBe("invalid_refresh_token");
    }

    [Fact]
    public async Task Refresh_WithoutCookie_Returns401()
    {
        var response = await factory.CreateHttpsClient().PostAsync("/api/v1/auth/refresh", null);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_RevokesRefreshToken()
    {
        var client = factory.CreateHttpsClient();
        await client.PostAsJsonAsync("/api/v1/auth/login", Credentials());

        (await client.PostAsync("/api/v1/auth/logout", null)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await client.PostAsync("/api/v1/auth/refresh", null)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_ReturnsUserFromToken()
    {
        var client = await factory.CreateAdminClientAsync();

        var json = await client.GetFromJsonAsync<JsonElement>("/api/v1/auth/me");

        json.GetProperty("email").GetString().ShouldBe(ApiFactory.AdminEmail);
        json.GetProperty("roles")[0].GetString().ShouldBe("Admin");
    }

    [Fact]
    public async Task AccessToken_ExpiresAfter15Minutes()
    {
        using var localFactory = new ApiFactory();
        var client = await localFactory.CreateAdminClientAsync();
        (await client.GetAsync("/api/v1/admin/categories")).StatusCode.ShouldBe(HttpStatusCode.OK);

        localFactory.Clock.Advance(TimeSpan.FromMinutes(16));

        (await client.GetAsync("/api/v1/admin/categories")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        // The refresh cookie still works and gives a fresh access token.
        (await client.PostAsync("/api/v1/auth/refresh", null)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("/api/v1/admin/menu-items")]
    [InlineData("/api/v1/admin/orders")]
    [InlineData("/api/v1/admin/categories")]
    public async Task AdminEndpoints_WithoutToken_Return401(string url)
    {
        var response = await factory.CreateHttpsClient().GetAsync(url);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await Code(response)).ShouldBe("unauthorized");
    }

    [Fact]
    public async Task AdminEndpoints_WithTamperedToken_Return401()
    {
        var client = await factory.CreateAdminClientAsync();
        var token = client.DefaultRequestHeaders.Authorization!.Parameter!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token[..^4] + "AAAA");

        (await client.GetAsync("/api/v1/admin/menu-items")).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AdminEndpoints_ForNonAdminUser_Return403()
    {
        const string email = "customer@test.jyothikitchen.sg";
        await CreateUserAsync(email, "Customer-Pass-123", role: null);
        var client = factory.CreateHttpsClient();
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", Credentials(email, "Customer-Pass-123"));
        var token = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync("/api/v1/admin/orders");

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await Code(response)).ShouldBe("forbidden");
    }

    private async Task CreateUserAsync(string email, string password, string? role)
    {
        factory.CreateClient(); // make sure the database exists
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        if (await users.FindByEmailAsync(email) is not null) return;
        var user = new ApplicationUser { UserName = email, Email = email, FullName = "Test User" };
        (await users.CreateAsync(user, password)).Succeeded.ShouldBeTrue();
        if (role is not null) await users.AddToRoleAsync(user, role);
    }
}
