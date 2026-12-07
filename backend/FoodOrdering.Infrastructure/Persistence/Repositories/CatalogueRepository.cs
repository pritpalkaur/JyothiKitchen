using FoodOrdering.Application.Common.Interfaces;
using FoodOrdering.Domain.Catalog;
using FoodOrdering.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.Infrastructure.Persistence.Repositories;

internal sealed class CatalogueRepository(AppDbContext db) : ICatalogueRepository
{
    public async Task<IReadOnlyList<Category>> GetActiveCategoriesAsync(CancellationToken cancellationToken = default) =>
        await db.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .Include(c => c.MenuItems)
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MenuItem>> GetMenuItemsAsync(MenuItemFilter filter, CancellationToken cancellationToken = default)
    {
        var query = db.MenuItems
            .AsNoTracking()
            .Include(i => i.Category)
            .Include(i => i.OptionGroups)
            .Where(i => i.Category.IsActive);

        if (filter.CategorySlug is not null) query = query.Where(i => i.Category.Slug == filter.CategorySlug);
        if (filter.VegetarianOnly) query = query.Where(i => i.IsVegetarian);
        if (filter.VeganOnly) query = query.Where(i => i.IsVegan);
        if (filter.FeaturedOnly) query = query.Where(i => i.IsFeatured);

        if (filter.MaxSpice is { } maxSpice)
        {
            // Spice levels are stored as strings, so compare by membership rather than "<=".
            var allowed = Enum.GetValues<SpiceLevel>().Where(level => level <= maxSpice).ToList();
            query = query.Where(i => allowed.Contains(i.SpiceLevel));
        }

        if (filter.Search is not null)
        {
            var term = filter.Search.ToLower();
            query = query.Where(i =>
                i.Name.ToLower().Contains(term)
                || (i.Description != null && i.Description.ToLower().Contains(term)));
        }

        return await query
            .OrderBy(i => i.Category.DisplayOrder).ThenBy(i => i.DisplayOrder).ThenBy(i => i.Name)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
    }

    public Task<MenuItem?> GetMenuItemBySlugAsync(string slug, CancellationToken cancellationToken = default) =>
        db.MenuItems
            .AsNoTracking()
            .Include(i => i.Category)
            .Include(i => i.OptionGroups).ThenInclude(link => link.OptionGroup).ThenInclude(g => g.Choices)
            .AsSplitQuery()
            .FirstOrDefaultAsync(i => i.Slug == slug && i.Category.IsActive, cancellationToken);

    public async Task<IReadOnlyList<Deal>> GetAvailableDealsAsync(DateTime utcNow, CancellationToken cancellationToken = default) =>
        await db.Deals
            .AsNoTracking()
            .Include(d => d.Slots)
            .Where(d => d.IsActive
                        && (d.ValidFromUtc == null || d.ValidFromUtc <= utcNow)
                        && (d.ValidToUtc == null || d.ValidToUtc > utcNow))
            .OrderBy(d => d.DisplayOrder).ThenBy(d => d.Name)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

    public Task<Deal?> GetDealBySlugAsync(string slug, CancellationToken cancellationToken = default) =>
        db.Deals
            .AsNoTracking()
            .Include(d => d.Slots).ThenInclude(s => s.EligibleItems).ThenInclude(i => i.Category)
            .Include(d => d.Slots).ThenInclude(s => s.EligibleItems).ThenInclude(i => i.OptionGroups)
            .AsSplitQuery()
            .FirstOrDefaultAsync(d => d.Slug == slug, cancellationToken);
}
