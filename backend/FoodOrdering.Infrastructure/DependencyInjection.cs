using FoodOrdering.Application.Admin.Catalogue;
using FoodOrdering.Application.Admin.Orders;
using FoodOrdering.Application.Auth;
using FoodOrdering.Application.Ordering;
using FoodOrdering.Application.Common.Interfaces;
using FoodOrdering.Infrastructure.Identity;
using FoodOrdering.Infrastructure.Persistence;
using FoodOrdering.Infrastructure.Persistence.Repositories;
using FoodOrdering.Infrastructure.Persistence.Interceptors;
using FoodOrdering.Infrastructure.Persistence.Seed;
using FoodOrdering.Infrastructure.Storage;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FoodOrdering.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers infrastructure services (EF Core, Identity, JWT issuing, image storage, seeding).</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<AuditableEntityInterceptor>();

        services.AddDbContext<AppDbContext>((sp, options) => options
            .UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
                sql.EnableRetryOnFailure(maxRetryCount: 3);
            })
            .AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>()));

        // Identity (users, roles, password hashing, lockout). Sign-in is token based, so no cookies/SignInManager.
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 10;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>();

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.Configure<AdminSeedOptions>(configuration.GetSection(AdminSeedOptions.SectionName));
        services.Configure<ImageStorageOptions>(configuration.GetSection(ImageStorageOptions.SectionName));
        services.Configure<OrderingOptions>(configuration.GetSection(OrderingOptions.SectionName));

        services.AddScoped<IAuthService, AuthService>();
        services.AddSingleton<IImageStorage, LocalImageStorage>();

        services.AddScoped<DbSeeder>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IStoreSettingsRepository, StoreSettingsRepository>();
        services.AddScoped<ICatalogueRepository, CatalogueRepository>();
        services.AddScoped<IAdminCatalogueRepository, AdminCatalogueRepository>();
        services.AddScoped<OrderRepository>();
        services.AddScoped<IOrderRepository>(sp => sp.GetRequiredService<OrderRepository>());
        services.AddScoped<ICheckoutOrderRepository>(sp => sp.GetRequiredService<OrderRepository>());
        services.AddScoped<ICheckoutCatalogueRepository, CheckoutCatalogueRepository>();

        services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

        return services;
    }
}
