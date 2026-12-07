using FoodOrdering.Domain.Common;

namespace FoodOrdering.Domain.Ordering;

/// <summary>A line on an order: either a menu item or a deal. Names and prices are snapshots.</summary>
public class OrderItem : BaseEntity
{
    public const int MaxQuantity = 50;

    private readonly List<OrderItemOption> _options = [];

    private OrderItem() { } // EF Core

    public int OrderId { get; private set; }
    public int? MenuItemId { get; private set; }
    public int? DealId { get; private set; }
    public string Name { get; private set; } = null!;
    public decimal BasePrice { get; private set; }
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }
    public decimal LineTotal { get; private set; }
    public string? Notes { get; private set; }

    public IReadOnlyCollection<OrderItemOption> Options => _options.AsReadOnly();

    public static OrderItem ForMenuItem(
        int menuItemId, string name, decimal basePrice, int quantity,
        IEnumerable<OrderItemOption>? options = null, string? notes = null) =>
        Create(menuItemId, null, name, basePrice, quantity, options, notes);

    public static OrderItem ForDeal(
        int dealId, string name, decimal dealPrice, int quantity,
        IEnumerable<OrderItemOption>? selections = null, string? notes = null) =>
        Create(null, dealId, name, dealPrice, quantity, selections, notes);

    private static OrderItem Create(
        int? menuItemId, int? dealId, string name, decimal basePrice, int quantity,
        IEnumerable<OrderItemOption>? options, string? notes)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new DomainException("Item name is required.");
        if (basePrice < 0) throw new DomainException("Item price cannot be negative.");
        if (quantity is < 1 or > MaxQuantity)
            throw new DomainException($"Quantity must be between 1 and {MaxQuantity}.");

        var item = new OrderItem
        {
            MenuItemId = menuItemId,
            DealId = dealId,
            Name = name.Trim(),
            BasePrice = Money.Round(basePrice),
            Quantity = quantity,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
        };
        item._options.AddRange(options ?? []);

        item.UnitPrice = Money.Round(item.BasePrice + item._options.Sum(o => o.PriceAdjustment));
        if (item.UnitPrice < 0) throw new DomainException("Item unit price cannot be negative.");
        item.LineTotal = Money.Round(item.UnitPrice * quantity);
        return item;
    }
}
