using FoodOrdering.Application.Common.Interfaces;
using FoodOrdering.Domain.Store;
using Microsoft.EntityFrameworkCore;

namespace FoodOrdering.Infrastructure.Persistence.Repositories;

internal sealed class StoreSettingsRepository(AppDbContext db) : IStoreSettingsRepository
{
    public Task<StoreSettings?> GetAsync(bool track = false, CancellationToken cancellationToken = default)
    {
        var query = db.StoreSettings.Include(s => s.OpeningHours).AsQueryable();
        if (!track) query = query.AsNoTracking();
        return query.OrderBy(s => s.Id).FirstOrDefaultAsync(cancellationToken);
    }
}
