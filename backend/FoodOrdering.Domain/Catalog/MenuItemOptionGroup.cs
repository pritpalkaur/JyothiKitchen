namespace FoodOrdering.Domain.Catalog;

/// <summary>Links an option group to a menu item, with its display position for that item.</summary>
public class MenuItemOptionGroup
{
    public int MenuItemId { get; set; }
    public MenuItem MenuItem { get; set; } = null!;

    public int OptionGroupId { get; set; }
    public OptionGroup OptionGroup { get; set; } = null!;

    public int DisplayOrder { get; set; }
}
