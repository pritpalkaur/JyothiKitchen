using FoodOrdering.Domain.Store;

namespace FoodOrdering.Application.Common.Interfaces;

public interface IStoreSettingsRepository
{
    /// <summary>Returns the outlet settings with opening hours, or null if not configured.</summary>
    /// <param name="track">True when the caller intends to modify and save the entity.</param>
    Task<StoreSettings?> GetAsync(bool track = false, CancellationToken cancellationToken = default);
}
