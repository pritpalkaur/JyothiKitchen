using FoodOrdering.Domain.Catalog;

namespace FoodOrdering.Application.Catalogue;

internal static class CatalogueMappings
{
    public static CategoryDto ToDto(this Category c) =>
        new(c.Id, c.Name, c.Slug, c.Description, c.ImageUrl, c.MenuItems.Count(i => i.IsAvailable));

    public static MenuItemSummaryDto ToSummaryDto(this MenuItem i) => new(
        i.Id, i.Name, i.Slug, i.Description, i.ImageUrl, i.Price, i.IsVegetarian, i.IsVegan, i.SpiceLevel,
        i.IsAvailable, i.IsFeatured, i.Category.Name, i.Category.Slug, i.OptionGroups.Count > 0);

    public static MenuItemDetailDto ToDetailDto(this MenuItem i) => new(
        i.Id, i.Name, i.Slug, i.Description, i.ImageUrl, i.Price, i.IsVegetarian, i.IsVegan, i.SpiceLevel,
        i.IsAvailable, i.IsFeatured, i.Category.Name, i.Category.Slug,
        i.OptionGroups
            .OrderBy(link => link.DisplayOrder)
            .Select(link => link.OptionGroup.ToDto())
            .ToList());

    public static OptionGroupDto ToDto(this OptionGroup g) => new(
        g.Id, g.Name, g.Description, g.SelectionType, g.MinSelections, g.MaxSelections, g.IsRequired,
        g.Choices
            .OrderBy(c => c.DisplayOrder)
            .Select(c => new OptionChoiceDto(c.Id, c.Name, c.PriceAdjustment, c.IsDefault, c.IsAvailable))
            .ToList());

    public static DealSummaryDto ToSummaryDto(this Deal d) => new(
        d.Id, d.Name, d.Slug, d.Description, d.ImageUrl, d.Price, d.ValidToUtc,
        d.Slots.OrderBy(s => s.DisplayOrder).Select(s => s.Name).ToList());

    public static DealDetailDto ToDetailDto(this Deal d) => new(
        d.Id, d.Name, d.Slug, d.Description, d.ImageUrl, d.Price, d.ValidToUtc,
        d.Slots
            .OrderBy(s => s.DisplayOrder)
            .Select(s => new DealSlotDto(s.Id, s.Name, s.Quantity,
                s.EligibleItems
                    .Where(i => i.Category.IsActive)
                    .OrderBy(i => i.Category.DisplayOrder).ThenBy(i => i.DisplayOrder)
                    .Select(i => new DealSlotItemDto(i.Id, i.Name, i.Slug, i.ImageUrl, i.IsVegetarian, i.IsVegan,
                        i.SpiceLevel, i.IsAvailable, i.OptionGroups.Count > 0))
                    .ToList()))
            .ToList());
}
