using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FoodOrdering.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers infrastructure services (EF Core DbContext, repositories, Identity, JWT).</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // DbContext, repositories and Identity are registered in Phase 2 / Phase 4.
        return services;
    }
}
