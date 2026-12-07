using FoodOrdering.Application.Common.Time;
using Shouldly;

namespace FoodOrdering.Tests.Application;

public class SingaporeTimeTests
{
    [Fact]
    public void FromUtc_AddsEightHours_AcrossMidnight()
    {
        var local = SingaporeTime.FromUtc(new DateTime(2026, 12, 31, 18, 30, 0, DateTimeKind.Utc));

        local.ShouldBe(new DateTime(2027, 1, 1, 2, 30, 0));
    }
}
