using FoodOrdering.Domain.Common;

namespace FoodOrdering.Domain.Catalog;

/// <summary>A fixed-price combo, e.g. "Curry Night for Two", made of slots the customer fills.</summary>
public class Deal : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }

    /// <summary>Fixed price in SGD, GST inclusive.</summary>
    public decimal Price { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime? ValidFromUtc { get; set; }
    public DateTime? ValidToUtc { get; set; }
    public int DisplayOrder { get; set; }

    public ICollection<DealSlot> Slots { get; set; } = [];

    public bool IsAvailableAt(DateTime utcNow) =>
        IsActive
        && (ValidFromUtc is null || utcNow >= ValidFromUtc)
        && (ValidToUtc is null || utcNow < ValidToUtc);
}
