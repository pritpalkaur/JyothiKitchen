using FoodOrdering.Domain.Common;

namespace FoodOrdering.Domain.Catalog;

/// <summary>One part of a deal, e.g. "Choose 2 curries", with the menu items eligible for it.</summary>
public class DealSlot : BaseEntity
{
    public int DealId { get; set; }
    public Deal Deal { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; } = 1;
    public int DisplayOrder { get; set; }

    public ICollection<MenuItem> EligibleItems { get; set; } = [];
}
