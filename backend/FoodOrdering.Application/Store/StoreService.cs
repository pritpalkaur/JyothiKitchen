using FoodOrdering.Application.Common.Interfaces;
using FoodOrdering.Application.Common.Results;
using FoodOrdering.Application.Common.Time;

namespace FoodOrdering.Application.Store;

public interface IStoreService
{
    Task<Result<StoreInfoDto>> GetAsync(CancellationToken cancellationToken = default);
}

public static class StoreErrors
{
    public static readonly Error NotConfigured =
        Error.NotFound("store_not_configured", "Store settings have not been configured.");
}

internal sealed class StoreService(IStoreSettingsRepository repository, TimeProvider timeProvider) : IStoreService
{
    public async Task<Result<StoreInfoDto>> GetAsync(CancellationToken cancellationToken = default)
    {
        var settings = await repository.GetAsync(track: false, cancellationToken);
        if (settings is null) return StoreErrors.NotConfigured;

        return settings.ToDto(SingaporeTime.Now(timeProvider));
    }
}
