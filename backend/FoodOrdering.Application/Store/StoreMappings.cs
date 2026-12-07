using System.Globalization;
using FoodOrdering.Domain.Store;

namespace FoodOrdering.Application.Store;

internal static class StoreMappings
{
    public static StoreInfoDto ToDto(this StoreSettings s, DateTime singaporeNow) => new(
        s.StoreName,
        s.PhoneNumber,
        s.Email,
        s.AddressLine,
        s.PostalCode,
        s.GstRate,
        PricesIncludeGst: true,
        s.DeliveryFee,
        s.FreeDeliveryThreshold,
        s.MinimumDeliveryOrder,
        s.PickupPrepMinutes,
        s.DeliveryEstimateMinutes,
        s.IsAcceptingOrders,
        s.IsOpenAt(singaporeNow),
        s.OpeningHours
            .OrderBy(h => ((int)h.DayOfWeek + 6) % 7) // Monday first
            .Select(h => new OpeningHoursDto(
                h.DayOfWeek,
                h.OpensAt.ToString("HH:mm", CultureInfo.InvariantCulture),
                h.ClosesAt.ToString("HH:mm", CultureInfo.InvariantCulture),
                h.IsClosed))
            .ToList());
}
