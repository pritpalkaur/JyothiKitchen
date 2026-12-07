using FoodOrdering.Application.Admin.Catalogue;
using FoodOrdering.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.Infrastructure.Persistence.Repositories;

internal sealed class AdminCatalogueRepository(AppDbContext db) : IAdminCatalogueRepository
{
    public async Task<IReadOnlyList<MenuItem>> GetMenuItemsAsync(AdminMenuQuery query, CancellationToken cancellationToken = default)
    {
        var items = db.MenuItems
            .AsNoTracking()
            .Include(i => i.Category)
            .Include(i => i.OptionGroups)
            .AsQueryable();

        if (query.CategoryId is { } categoryId) items = items.Where(i => i.CategoryId == categoryId);
        if (query.Search is { } search)
        {
            var term = search.ToLower();
            items = items.Where(i => i.Name.ToLower().Contains(term) || i.Slug.Contains(term));
        }

        return await items
            .OrderBy(i => i.Category.DisplayOrder).ThenBy(i => i.DisplayOrder).ThenBy(i => i.Name)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
    }

    public Task<MenuItem?> GetMenuItemAsync(int id, CancellationToken cancellationToken = default) =>
        db.MenuItems
            .Include(i => i.Category)
            .Include(i => i.OptionGroups)
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken cancellationToken = default) =>
        await db.Categories
            .AsNoTracking()
            .Include(c => c.MenuItems)
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);

    public Task<Category?> GetCategoryAsync(int id, CancellationToken cancellationToken = default) =>
        db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<OptionGroup>> GetOptionGroupsAsync(CancellationToken cancellationToken = default) =>
        await db.OptionGroups
            .AsNoTracking()
            .Include(g => g.Choices)
            .OrderBy(g => g.Name)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<int>> GetExistingOptionGroupIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default)
    {
        var list = ids.Distinct().ToList();
        return await db.OptionGroups.Where(g => list.Contains(g.Id)).Select(g => g.Id).ToListAsync(cancellationToken);
    }

    public Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken = default) =>
        db.MenuItems.AnyAsync(i => i.Slug == slug, cancellationToken);

    public void Add(MenuItem item) => db.MenuItems.Add(item);
}
