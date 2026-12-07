using FoodOrdering.Domain.Common;
using FoodOrdering.Domain.Ordering;

namespace FoodOrdering.Domain.Customers;

/// <summary>An address saved to a customer's account for quick checkout.</summary>
public class CustomerAddress : AuditableEntity
{
    public string UserId { get; set; } = string.Empty;

    /// <summary>Friendly label, e.g. "Home" or "Office".</summary>
    public string Label { get; set; } = string.Empty;
    public string AddressLine { get; set; } = string.Empty;
    public string? UnitNumber { get; set; }
    public string? BuildingName { get; set; }
    public string PostalCode { get; set; } = string.Empty;
    public bool IsDefault { get; set; }

    public DeliveryAddress ToDeliveryAddress() => new(AddressLine, UnitNumber, BuildingName, PostalCode);
}
