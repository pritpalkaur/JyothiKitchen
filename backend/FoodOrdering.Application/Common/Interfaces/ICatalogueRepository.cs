using FoodOrdering.Domain.Catalog;
using FoodOrdering.Domain.Enums;

namespace FoodOrdering.Application.Common.Interfaces;

/// <summary>Filters for browsing the menu. All criteria are optional and combined with AND.</summary>
public sealed record MenuItemFilter(
    string? CategorySlug = null,
    bool VegetarianOnly = false,
    bool VeganOnly = false,
    SpiceLevel? MaxSpice = null,
    bool FeaturedOnly = false,
    string? Search = null);

/// <summary>Read-only access to the catalogue (entities are returned untracked).</summary>
public interface ICatalogueRepository
{
    /// <summary>Active categories ordered for display, with their menu items loaded.</summary>
    Task<IReadOnlyList<Category>> GetActiveCategoriesAsync(CancellationToken cancellationToken = default);

    /// <summary>Menu items in active categories matching the filter, with category and option-group links loaded.</summary>
    Task<IReadOnlyList<MenuItem>> GetMenuItemsAsync(MenuItemFilter filter, CancellationToken cancellationToken = default);

    /// <summary>A menu item in an active category, with option groups and choices loaded.</summary>
    Task<MenuItem?> GetMenuItemBySlugAsync(string slug, CancellationToken cancellationToken = default);

    /// <summary>Deals that are active and within their validity window at <paramref name="utcNow"/>.</summary>
    Task<IReadOnlyList<Deal>> GetAvailableDealsAsync(DateTime utcNow, CancellationToken cancellationToken = default);

    /// <summary>A deal with its slots and eligible items loaded (regardless of availability).</summary>
    Task<Deal?> GetDealBySlugAsync(string slug, CancellationToken cancellationToken = default);
}
