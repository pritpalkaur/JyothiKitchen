namespace FoodOrdering.Application.Common.Time;

/// <summary>Converts between UTC (stored) and Singapore local time (business rules, display).</summary>
public static class SingaporeTime
{
    public static TimeZoneInfo Zone { get; } = ResolveZone();

    public static DateTime FromUtc(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

    public static DateTime Now(TimeProvider timeProvider) => FromUtc(timeProvider.GetUtcNow().UtcDateTime);

    private static TimeZoneInfo ResolveZone()
    {
        foreach (var id in new[] { "Asia/Singapore", "Singapore Standard Time" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
            {
                // try next id
            }
        }

        // Singapore has no daylight saving; UTC+8 is always correct.
        return TimeZoneInfo.CreateCustomTimeZone("SGT", TimeSpan.FromHours(8), "Singapore Time", "Singapore Time");
    }
}
