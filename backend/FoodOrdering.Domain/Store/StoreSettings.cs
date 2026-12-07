using FoodOrdering.Domain.Common;

namespace FoodOrdering.Domain.Store;

/// <summary>Single-row configuration for the outlet: contact details, fees and hours.</summary>
public class StoreSettings : AuditableEntity
{
    public string StoreName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string AddressLine { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;

    /// <summary>GST rate, e.g. 0.09 for 9%. Menu prices are GST inclusive.</summary>
    public decimal GstRate { get; set; } = 0.09m;

    public decimal DeliveryFee { get; set; }

    /// <summary>Order subtotal at or above which delivery is free. Null means never free.</summary>
    public decimal? FreeDeliveryThreshold { get; set; }

    /// <summary>Minimum subtotal for delivery orders.</summary>
    public decimal MinimumDeliveryOrder { get; set; }

    public int PickupPrepMinutes { get; set; } = 20;
    public int DeliveryEstimateMinutes { get; set; } = 45;
    public bool IsAcceptingOrders { get; set; } = true;

    public ICollection<OpeningHours> OpeningHours { get; set; } = [];

    public decimal CalculateDeliveryFee(decimal subtotal) =>
        FreeDeliveryThreshold is { } threshold && subtotal >= threshold ? 0m : DeliveryFee;

    /// <summary>Whether the store takes orders at the given Singapore local time.</summary>
    public bool IsOpenAt(DateTime singaporeLocalTime)
    {
        if (!IsAcceptingOrders) return false;
        var today = OpeningHours.FirstOrDefault(h => h.DayOfWeek == singaporeLocalTime.DayOfWeek);
        return today is not null && today.IsOpenAt(TimeOnly.FromDateTime(singaporeLocalTime));
    }
}
