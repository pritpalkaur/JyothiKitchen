using FoodOrdering.Domain.Catalog;
using FoodOrdering.Domain.Common;
using FoodOrdering.Domain.Ordering;

namespace FoodOrdering.Application.Ordering;

/// <summary>A cart line priced from the catalogue: either an order item, or the reason it can't be ordered.</summary>
internal sealed record PricedLine(int Index, string Name, int Quantity, OrderItem? Item, IReadOnlyList<string> Details, string? Problem);

/// <summary>
/// Prices cart lines from the database. Nothing the client sends about prices is used; option choices
/// and deal picks are checked against the dish's option groups and the deal's slots.
/// </summary>
internal sealed class OrderPricer(ICheckoutCatalogueRepository catalogue)
{
    public async Task<IReadOnlyList<PricedLine>> PriceAsync(
        IReadOnlyList<CartLineRequest> lines, DateTime utcNow, CancellationToken cancellationToken)
    {
        var itemSlugs = lines.Where(l => l.MenuItemSlug is not null).Select(l => Normalise(l.MenuItemSlug!)).Distinct().ToList();
        var dealSlugs = lines.Where(l => l.DealSlug is not null).Select(l => Normalise(l.DealSlug!)).Distinct().ToList();

        var items = itemSlugs.Count == 0 ? [] : await catalogue.GetMenuItemsBySlugsAsync(itemSlugs, cancellationToken);
        var deals = dealSlugs.Count == 0 ? [] : await catalogue.GetDealsBySlugsAsync(dealSlugs, cancellationToken);
        var itemsBySlug = items.ToDictionary(i => i.Slug);
        var dealsBySlug = deals.ToDictionary(d => d.Slug);

        return lines.Select((line, index) => line.MenuItemSlug is not null
                ? PriceItem(index, line, itemsBySlug.GetValueOrDefault(Normalise(line.MenuItemSlug)))
                : PriceDeal(index, line, dealsBySlug.GetValueOrDefault(Normalise(line.DealSlug!)), utcNow))
            .ToList();
    }

    private static PricedLine PriceItem(int index, CartLineRequest line, MenuItem? item)
    {
        if (item is null || !item.Category.IsActive)
            return Problem(index, line, line.MenuItemSlug!, "This dish is no longer on the menu.");
        if (!item.IsAvailable)
            return Problem(index, line, item.Name, $"{item.Name} is sold out.");

        var chosen = (line.OptionChoiceIds ?? []).Distinct().ToList();
        var groups = item.OptionGroups.OrderBy(l => l.DisplayOrder).Select(l => l.OptionGroup).ToList();
        var choicesById = groups.SelectMany(g => g.Choices.Select(c => (Group: g, Choice: c))).ToDictionary(x => x.Choice.Id);

        if (chosen.Any(id => !choicesById.ContainsKey(id)))
            return Problem(index, line, item.Name, $"Some options chosen for {item.Name} are no longer offered. Please choose again.");

        var options = new List<OrderItemOption>();
        var details = new List<string>();
        foreach (var group in groups)
        {
            var picked = group.Choices.Where(c => chosen.Contains(c.Id)).OrderBy(c => c.DisplayOrder).ToList();
            if (picked.Any(c => !c.IsAvailable))
                return Problem(index, line, item.Name, $"{string.Join(", ", picked.Where(c => !c.IsAvailable).Select(c => c.Name))} is not available for {item.Name} right now.");
            if (picked.Count < group.MinSelections)
                return Problem(index, line, item.Name, group.MinSelections == 1
                    ? $"Choose a {group.Name.ToLowerInvariant()} for {item.Name}."
                    : $"Choose at least {group.MinSelections} for {group.Name} on {item.Name}.");
            if (picked.Count > group.MaxSelections)
                return Problem(index, line, item.Name, $"Choose at most {group.MaxSelections} for {group.Name} on {item.Name}.");

            options.AddRange(picked.Select(c => new OrderItemOption(group.Name, c.Name, c.PriceAdjustment)));
            if (picked.Count > 0) details.Add($"{group.Name}: {string.Join(", ", picked.Select(c => c.Name))}");
        }

        var orderItem = OrderItem.ForMenuItem(item.Id, item.Name, item.Price, line.Quantity, options, line.Notes);
        return new PricedLine(index, item.Name, line.Quantity, orderItem, details, null);
    }

    private static PricedLine PriceDeal(int index, CartLineRequest line, Deal? deal, DateTime utcNow)
    {
        if (deal is null || !deal.IsAvailableAt(utcNow))
            return Problem(index, line, deal?.Name ?? line.DealSlug!, "This deal is no longer available.");

        var selections = line.DealSelections ?? [];
        var slots = deal.Slots.OrderBy(s => s.DisplayOrder).ToList();
        if (selections.Any(s => slots.All(slot => slot.Id != s.SlotId)) || selections.Select(s => s.SlotId).Distinct().Count() != selections.Count)
            return Problem(index, line, deal.Name, $"The choices for {deal.Name} don't match the current deal. Please build it again.");

        var options = new List<OrderItemOption>();
        var details = new List<string>();
        foreach (var slot in slots)
        {
            var ids = selections.FirstOrDefault(s => s.SlotId == slot.Id)?.MenuItemIds ?? [];
            if (ids.Count != slot.Quantity)
                return Problem(index, line, deal.Name, $"Make {slot.Quantity} choice{(slot.Quantity == 1 ? "" : "s")} for \"{slot.Name}\" in {deal.Name}.");

            var names = new List<string>();
            foreach (var id in ids)
            {
                var dish = slot.EligibleItems.FirstOrDefault(i => i.Id == id);
                if (dish is null)
                    return Problem(index, line, deal.Name, $"A dish chosen for \"{slot.Name}\" isn't part of {deal.Name}.");
                if (!dish.IsAvailable || !dish.Category.IsActive)
                    return Problem(index, line, deal.Name, $"{dish.Name} is sold out. Choose another dish for \"{slot.Name}\".");
                options.Add(new OrderItemOption(slot.Name, dish.Name, 0m));
                names.Add(dish.Name);
            }

            details.Add($"{slot.Name}: {string.Join(", ", names)}");
        }

        var orderItem = OrderItem.ForDeal(deal.Id, deal.Name, deal.Price, line.Quantity, options, line.Notes);
        return new PricedLine(index, deal.Name, line.Quantity, orderItem, details, null);
    }

    private static PricedLine Problem(int index, CartLineRequest line, string name, string problem) =>
        new(index, name, line.Quantity, null, [], problem);

    private static string Normalise(string slug) => slug.Trim().ToLowerInvariant();

    public static decimal Subtotal(IEnumerable<PricedLine> lines) =>
        Money.Round(lines.Where(l => l.Item is not null).Sum(l => l.Item!.LineTotal));
}
