namespace FoodOrdering.Domain.Enums;

public enum SelectionType
{
    /// <summary>Pick exactly one (radio buttons).</summary>
    Single = 1,

    /// <summary>Pick between MinSelections and MaxSelections (checkboxes).</summary>
    Multiple = 2,
}
