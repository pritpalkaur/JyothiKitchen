namespace FoodOrdering.Application.Store;

/// <summary>Public outlet information shown in the storefront and used at checkout.</summary>
/// <param name="IsOpenNow">Whether the store is open right now, in Singapore time.</param>
public sealed record StoreInfoDto(
    string StoreName,
    string PhoneNumber,
    string Email,
    string AddressLine,
    string PostalCode,
    decimal GstRate,
    bool PricesIncludeGst,
    decimal DeliveryFee,
    decimal? FreeDeliveryThreshold,
    decimal MinimumDeliveryOrder,
    int PickupPrepMinutes,
    int DeliveryEstimateMinutes,
    bool IsAcceptingOrders,
    bool IsOpenNow,
    IReadOnlyList<OpeningHoursDto> OpeningHours);

/// <param name="OpensAt">Local time, "HH:mm".</param>
/// <param name="ClosesAt">Local time, "HH:mm".</param>
public sealed record OpeningHoursDto(DayOfWeek DayOfWeek, string OpensAt, string ClosesAt, bool IsClosed);
