using FoodOrdering.Application.Ordering;
using FoodOrdering.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.Infrastructure.Persistence.Repositories;

internal sealed class CheckoutCatalogueRepository(AppDbContext db) : ICheckoutCatalogueRepository
{
    public async Task<IReadOnlyList<MenuItem>> GetMenuItemsBySlugsAsync(IReadOnlyCollection<string> slugs, CancellationToken cancellationToken = default) =>
        await db.MenuItems
            .AsNoTracking()
            .Include(i => i.Category)
            .Include(i => i.OptionGroups).ThenInclude(l => l.OptionGroup).ThenInclude(g => g.Choices)
            .Where(i => slugs.Contains(i.Slug))
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Deal>> GetDealsBySlugsAsync(IReadOnlyCollection<string> slugs, CancellationToken cancellationToken = default) =>
        await db.Deals
            .AsNoTracking()
            .Include(d => d.Slots).ThenInclude(s => s.EligibleItems).ThenInclude(i => i.Category)
            .Where(d => slugs.Contains(d.Slug))
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
}
