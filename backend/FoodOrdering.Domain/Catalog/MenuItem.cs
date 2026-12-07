using FoodOrdering.Domain.Common;
using FoodOrdering.Domain.Enums;

namespace FoodOrdering.Domain.Catalog;

public class MenuItem : AuditableEntity
{
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }

    /// <summary>Base price in SGD, GST inclusive.</summary>
    public decimal Price { get; set; }

    public bool IsVegetarian { get; set; }
    public bool IsVegan { get; set; }
    public SpiceLevel SpiceLevel { get; set; }
    public bool IsAvailable { get; set; } = true;
    public bool IsFeatured { get; set; }
    public int DisplayOrder { get; set; }

    public ICollection<MenuItemOptionGroup> OptionGroups { get; set; } = [];
    public ICollection<DealSlot> DealSlots { get; set; } = [];
}
