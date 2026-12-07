using FoodOrdering.Domain.Common;

namespace FoodOrdering.Domain.Catalog;

public class OptionChoice : BaseEntity
{
    public int OptionGroupId { get; set; }
    public OptionGroup OptionGroup { get; set; } = null!;

    public string Name { get; set; } = string.Empty;

    /// <summary>Amount added to the item price (GST inclusive). Zero for free choices.</summary>
    public decimal PriceAdjustment { get; set; }

    public bool IsDefault { get; set; }
    public bool IsAvailable { get; set; } = true;
    public int DisplayOrder { get; set; }
}
