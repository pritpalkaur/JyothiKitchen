using FluentValidation;
using FoodOrdering.Infrastructure.Persistence;
using FoodOrdering.Infrastructure.Persistence.Interceptors;
using FoodOrdering.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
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

    public FakeTimeProvider Clock { get; } = new(FixedUtcNow);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "unused-replaced-by-sqlite");

        builder.ConfigureTestServices(services =>
        {
            _connection.Open();

            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.AddDbContext<AppDbContext>((sp, options) => options
                .UseSqlite(_connection)
                .AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>()));

            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);

            // Test-only endpoints used to exercise error handling and validation.
            services.AddControllers().AddApplicationPart(typeof(ApiFactory).Assembly);
            services.AddScoped<IValidator<SampleAddressRequest>, SampleAddressRequestValidator>();
        });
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
        if (disposing) _connection.Dispose();
    }
}
