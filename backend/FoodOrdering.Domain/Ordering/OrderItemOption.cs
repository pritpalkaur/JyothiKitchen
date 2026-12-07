using FoodOrdering.Domain.Common;

namespace FoodOrdering.Domain.Ordering;

/// <summary>
/// Snapshot of a chosen customisation (or a deal slot selection) at the time of ordering,
/// e.g. GroupName "Spice Level", ChoiceName "Hot".
/// </summary>
public class OrderItemOption : BaseEntity
{
    private OrderItemOption() { } // EF Core

    public OrderItemOption(string groupName, string choiceName, decimal priceAdjustment)
    {
        if (string.IsNullOrWhiteSpace(groupName)) throw new DomainException("Option group name is required.");
        if (string.IsNullOrWhiteSpace(choiceName)) throw new DomainException("Option choice name is required.");

        GroupName = groupName.Trim();
        ChoiceName = choiceName.Trim();
        PriceAdjustment = Money.Round(priceAdjustment);
    }

    public int OrderItemId { get; private set; }
    public string GroupName { get; private set; } = null!;
    public string ChoiceName { get; private set; } = null!;
    public decimal PriceAdjustment { get; private set; }
}
