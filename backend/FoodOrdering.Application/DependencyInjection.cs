using FluentValidation;
using FoodOrdering.Application.Admin.Catalogue;
using FoodOrdering.Application.Admin.Orders;
using FoodOrdering.Application.Catalogue;
using FoodOrdering.Application.Ordering;
using FoodOrdering.Application.Store;
using Microsoft.Extensions.DependencyInjection;

namespace FoodOrdering.Application;

public static class DependencyInjection
{
    /// <summary>Registers application-layer services (use cases, validators).</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(AssemblyReference).Assembly, includeInternalTypes: true);

        services.AddScoped<IStoreService, StoreService>();
        services.AddScoped<ICatalogueService, CatalogueService>();
        services.AddScoped<IAdminCatalogueService, AdminCatalogueService>();
        services.AddScoped<IAdminOrderService, AdminOrderService>();
        services.AddScoped<ICheckoutService, CheckoutService>();

        return services;
    }
}
