using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentValidation;
using FoodOrdering.Infrastructure.Persistence;
using FoodOrdering.Infrastructure.Persistence.Interceptors;
using FoodOrdering.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace FoodOrdering.Tests.Api;

/// <summary>
/// Runs the real API pipeline in memory against an in-memory SQLite database seeded with the
/// starter menu. The clock is fixed at Monday 13:00 Singapore time.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public static readonly DateTimeOffset FixedUtcNow = new(2026, 12, 7, 5, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public const string AdminEmail = "admin@test.jyothikitchen.sg";
    public const string AdminPassword = "Test-Admin-Pass-123";

    public FakeTimeProvider Clock { get; } = new(FixedUtcNow);

    /// <summary>Per-factory folder for uploaded pictures, deleted on dispose.</summary>
    public string UploadsPath { get; } = Path.Combine(Path.GetTempPath(), "jk-tests-" + Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "unused-replaced-by-sqlite");
        builder.UseSetting("Jwt:Key", "test-signing-key-that-is-at-least-32-bytes-long!");
        builder.UseSetting("AdminSeed:Email", AdminEmail);
        builder.UseSetting("AdminSeed:Password", AdminPassword);
        builder.UseSetting("Seed:SampleOrders", "true");
        builder.UseSetting("RateLimiting:AuthPermitLimit", "1000");
        builder.UseSetting("RateLimiting:CheckoutPermitLimit", "1000");
        builder.UseSetting("ImageStorage:RootPath", UploadsPath);

        builder.ConfigureTestServices(services =>
        {
            _connection.Open();

            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.AddDbContext<AppDbContext>((sp, options) => options
                .UseSqlite(_connection)
                .ReplaceService<IModelCustomizer, SqliteModelCustomizer>()
                .AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>()));

            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);

            // Test-only endpoints used to exercise error handling and validation.
            services.AddControllers().AddApplicationPart(typeof(ApiFactory).Assembly);
            services.AddScoped<IValidator<SampleAddressRequest>, SampleAddressRequestValidator>();
        });
    }

    /// <summary>An HTTPS client that keeps cookies (the refresh cookie is Secure).</summary>
    public HttpClient CreateHttpsClient() =>
        CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = true });

    /// <summary>A client already signed in as the seeded admin.</summary>
    public async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = CreateHttpsClient();
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email = AdminEmail, password = AdminPassword });
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Admin login failed: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return client;
    }

    protected override void ConfigureClient(HttpClient client)
    {
        base.ConfigureClient(client);
        EnsureDatabase();
    }

    private bool _initialised;
    private readonly object _lock = new();

    private void EnsureDatabase()
    {
        lock (_lock)
        {
            if (_initialised) return;
            using var scope = Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Database.EnsureCreated();
            scope.ServiceProvider.GetRequiredService<DbSeeder>().SeedAsync().GetAwaiter().GetResult();
            _initialised = true;
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
            try { if (Directory.Exists(UploadsPath)) Directory.Delete(UploadsPath, recursive: true); } catch (IOException) { }
        }
    }
}
