using FoodOrdering.Domain.Common;

namespace FoodOrdering.Domain.Store;

/// <summary>Opening hours for one day of the week (Singapore local time, same-day open/close).</summary>
public class OpeningHours : BaseEntity
{
    public int StoreSettingsId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly OpensAt { get; set; }
    public TimeOnly ClosesAt { get; set; }
    public bool IsClosed { get; set; }

    public bool IsOpenAt(TimeOnly localTime) => !IsClosed && localTime >= OpensAt && localTime < ClosesAt;
}
