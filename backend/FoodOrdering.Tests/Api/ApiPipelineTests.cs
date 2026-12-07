using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FoodOrdering.Api.Filters;
using FoodOrdering.Api.Middleware;
using Shouldly;

namespace FoodOrdering.Tests.Api;

public class ApiPipelineTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static async Task<JsonElement> ReadJson(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task Store_ReturnsSeededSettings_WithOpenNowInSingaporeTime()
    {
        var response = await _client.GetAsync("/api/v1/store");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var json = await ReadJson(response);
        json.GetProperty("storeName").GetString().ShouldBe("Jyothi Kitchen");
        json.GetProperty("gstRate").GetDecimal().ShouldBe(0.09m);
        json.GetProperty("isOpenNow").GetBoolean().ShouldBeTrue(); // Monday 13:00 SGT
        json.GetProperty("openingHours")[0].GetProperty("dayOfWeek").GetString().ShouldBe("Monday");
    }

    [Fact]
    public async Task Health_IsHealthy_IncludingDatabase()
    {
        var response = await _client.GetAsync("/health");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).ShouldBe("Healthy");
    }

    [Fact]
    public async Task CorrelationId_IsGenerated_OrEchoed()
    {
        var generated = await _client.GetAsync("/health");
        generated.Headers.GetValues(CorrelationIdMiddleware.HeaderName).Single().Length.ShouldBe(32);

        var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "order-check-123");
        var echoed = await _client.SendAsync(request);
        echoed.Headers.GetValues(CorrelationIdMiddleware.HeaderName).Single().ShouldBe("order-check-123");
    }

    [Fact]
    public async Task CorrelationId_RejectsUnsafeValues()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.TryAddWithoutValidation(CorrelationIdMiddleware.HeaderName, "bad value with spaces");

        var response = await _client.SendAsync(request);

        response.Headers.GetValues(CorrelationIdMiddleware.HeaderName).Single().ShouldNotBe("bad value with spaces");
    }

    [Fact]
    public async Task DomainException_Returns422ProblemWithMessage()
    {
        var response = await _client.GetAsync("/_test/domain-error");

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        var json = await ReadJson(response);
        json.GetProperty("code").GetString().ShouldBe("business_rule");
        json.GetProperty("detail").GetString().ShouldBe("Cash on delivery is only available for delivery orders.");
        json.TryGetProperty("correlationId", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task ConcurrencyException_Returns409()
    {
        var response = await _client.GetAsync("/_test/concurrency");

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await ReadJson(response)).GetProperty("code").GetString().ShouldBe("concurrency_conflict");
    }

    [Fact]
    public async Task UnexpectedException_Returns500_WithoutLeakingDetails()
    {
        var response = await _client.GetAsync("/_test/crash");

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        var body = await response.Content.ReadAsStringAsync();
        body.ShouldNotContain("SECRET");
        body.ShouldNotContain("InvalidOperationException");
        body.ShouldContain("server_error");
    }

    [Fact]
    public async Task ResultError_MapsToStatusAndCode()
    {
        var response = await _client.GetAsync("/_test/result-error");

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var json = await ReadJson(response);
        json.GetProperty("code").GetString().ShouldBe("slot_full");
        json.GetProperty("detail").GetString().ShouldBe("That time slot is full.");
    }

    [Fact]
    public async Task Validation_Returns400_WithCamelCaseFieldErrors()
    {
        var response = await _client.PostAsJsonAsync("/_test/validate",
            new { name = "", phone = "1234", address = new { postalCode = "12" } });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var json = await ReadJson(response);
        json.GetProperty("code").GetString().ShouldBe("validation_failed");
        var errors = json.GetProperty("errors");
        errors.TryGetProperty("name", out _).ShouldBeTrue();
        errors.TryGetProperty("phone", out _).ShouldBeTrue();
        errors.TryGetProperty("address.postalCode", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task Validation_PassesValidRequest()
    {
        var response = await _client.PostAsJsonAsync("/_test/validate",
            new { name = "Priya", phone = "9123 4567", address = new { postalCode = "560123" } });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task UnknownRoute_Returns404Problem()
    {
        var response = await _client.GetAsync("/api/v1/does-not-exist");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
    }

    [Theory]
    [InlineData("Address.PostalCode", "address.postalCode")]
    [InlineData("Items[0].Quantity", "items[0].quantity")]
    [InlineData("Name", "name")]
    public void ToCamelCasePath(string input, string expected) =>
        FluentValidationFilter.ToCamelCasePath(input).ShouldBe(expected);
}
