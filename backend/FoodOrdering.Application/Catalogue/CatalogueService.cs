using FoodOrdering.Application.Common.Interfaces;
using FoodOrdering.Application.Common.Results;

namespace FoodOrdering.Application.Catalogue;

public interface ICatalogueService
{
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MenuItemSummaryDto>> GetMenuAsync(MenuQuery query, CancellationToken cancellationToken = default);
    Task<Result<MenuItemDetailDto>> GetMenuItemAsync(string slug, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DealSummaryDto>> GetDealsAsync(CancellationToken cancellationToken = default);
    Task<Result<DealDetailDto>> GetDealAsync(string slug, CancellationToken cancellationToken = default);
}

public static class CatalogueErrors
{
    public static Error MenuItemNotFound(string slug) =>
        Error.NotFound("menu_item_not_found", $"No dish found with slug '{slug}'.");

    public static Error DealNotFound(string slug) =>
        Error.NotFound("deal_not_found", $"No current deal found with slug '{slug}'.");
}

internal sealed class CatalogueService(ICatalogueRepository repository, TimeProvider timeProvider) : ICatalogueService
{
    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        var categories = await repository.GetActiveCategoriesAsync(cancellationToken);
        return categories.Select(c => c.ToDto()).ToList();
    }

    public async Task<IReadOnlyList<MenuItemSummaryDto>> GetMenuAsync(MenuQuery query, CancellationToken cancellationToken = default)
    {
        var filter = new MenuItemFilter(
            CategorySlug: Normalise(query.Category),
            VegetarianOnly: query.Vegetarian == true,
            VeganOnly: query.Vegan == true,
            MaxSpice: query.MaxSpice,
            FeaturedOnly: query.Featured == true,
            Search: Normalise(query.Search));

        var items = await repository.GetMenuItemsAsync(filter, cancellationToken);
        return items.Select(i => i.ToSummaryDto()).ToList();
    }

    public async Task<Result<MenuItemDetailDto>> GetMenuItemAsync(string slug, CancellationToken cancellationToken = default)
    {
        var item = await repository.GetMenuItemBySlugAsync(slug.Trim().ToLowerInvariant(), cancellationToken);
        return item is null ? CatalogueErrors.MenuItemNotFound(slug) : item.ToDetailDto();
    }

    public async Task<IReadOnlyList<DealSummaryDto>> GetDealsAsync(CancellationToken cancellationToken = default)
    {
        var deals = await repository.GetAvailableDealsAsync(timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        return deals.Select(d => d.ToSummaryDto()).ToList();
    }

    public async Task<Result<DealDetailDto>> GetDealAsync(string slug, CancellationToken cancellationToken = default)
    {
        var deal = await repository.GetDealBySlugAsync(slug.Trim().ToLowerInvariant(), cancellationToken);
        if (deal is null || !deal.IsAvailableAt(timeProvider.GetUtcNow().UtcDateTime))
            return CatalogueErrors.DealNotFound(slug);

        return deal.ToDetailDto();
    }

    private static string? Normalise(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToLowerInvariant();
}
