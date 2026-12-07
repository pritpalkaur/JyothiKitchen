using FoodOrdering.Domain.Common;
using FoodOrdering.Domain.Enums;

namespace FoodOrdering.Domain.Catalog;

/// <summary>A reusable set of customisation choices, e.g. "Spice Level" or "Add Rice or Bread".</summary>
public class OptionGroup : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public SelectionType SelectionType { get; set; }
    public int MinSelections { get; set; }
    public int MaxSelections { get; set; } = 1;

    public bool IsRequired => MinSelections > 0;

    public ICollection<OptionChoice> Choices { get; set; } = [];
    public ICollection<MenuItemOptionGroup> MenuItems { get; set; } = [];
}
