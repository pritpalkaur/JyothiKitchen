using FoodOrdering.Domain.Common;
using Shouldly;

namespace FoodOrdering.Tests.Domain;

public class SingaporeFormatsTests
{
    [Theory]
    [InlineData("560123", true)]
    [InlineData("018956", true)]
    [InlineData("56012", false)]
    [InlineData("5601234", false)]
    [InlineData("56O123", false)]
    [InlineData(null, false)]
    public void PostalCode(string? value, bool expected) =>
        SingaporeFormats.IsValidPostalCode(value).ShouldBe(expected);

    [Theory]
    [InlineData("+6591234567", true)]
    [InlineData("+6581234567", true)]
    [InlineData("+6561234567", true)]
    [InlineData("+6531234567", true)]
    [InlineData("+6571234567", false)]  // 7 is not a valid SG prefix
    [InlineData("91234567", false)]     // must be normalised with +65
    [InlineData("+659123456", false)]
    [InlineData("+65 9123 4567", false)]
    public void PhoneNumber(string value, bool expected) =>
        SingaporeFormats.IsValidPhoneNumber(value).ShouldBe(expected);
}
