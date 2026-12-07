using FoodOrdering.Application.Common.Validation;
using Shouldly;

namespace FoodOrdering.Tests.Application;

public class PhoneNumberNormalizerTests
{
    [Theory]
    [InlineData("91234567", "+6591234567")]
    [InlineData("9123 4567", "+6591234567")]
    [InlineData("+65 9123 4567", "+6591234567")]
    [InlineData("+65-9123-4567", "+6591234567")]
    [InlineData("(+65) 6123 4567", "+6561234567")]
    [InlineData("6591234567", "+6591234567")]
    [InlineData("006581234567", "+6581234567")]
    [InlineData("  31234567 ", "+6531234567")]
    public void Normalize_AcceptsCommonFormats(string input, string expected) =>
        PhoneNumberNormalizer.Normalize(input).ShouldBe(expected);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("71234567")]     // invalid prefix
    [InlineData("9123456")]      // too short
    [InlineData("912345678")]    // too long
    [InlineData("+60123456789")] // Malaysian number
    [InlineData("9123abcd")]
    public void Normalize_RejectsInvalidNumbers(string? input) =>
        PhoneNumberNormalizer.Normalize(input).ShouldBeNull();
}
