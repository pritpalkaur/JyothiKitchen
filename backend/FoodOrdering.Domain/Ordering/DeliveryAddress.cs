using FoodOrdering.Domain.Common;

namespace FoodOrdering.Domain.Ordering;

/// <summary>Singapore delivery address, e.g. "Blk 123 Ang Mo Kio Ave 3", "#05-123", 560123.</summary>
public class DeliveryAddress
{
    private DeliveryAddress() { } // EF Core

    public DeliveryAddress(string addressLine, string? unitNumber, string? buildingName, string postalCode)
    {
        if (string.IsNullOrWhiteSpace(addressLine)) throw new DomainException("Address line is required.");
        if (!SingaporeFormats.IsValidPostalCode(postalCode))
            throw new DomainException("Postal code must be 6 digits.");

        AddressLine = addressLine.Trim();
        UnitNumber = string.IsNullOrWhiteSpace(unitNumber) ? null : unitNumber.Trim();
        BuildingName = string.IsNullOrWhiteSpace(buildingName) ? null : buildingName.Trim();
        PostalCode = postalCode;
    }

    public string AddressLine { get; private set; } = null!;
    public string? UnitNumber { get; private set; }
    public string? BuildingName { get; private set; }
    public string PostalCode { get; private set; } = null!;
}
