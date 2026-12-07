using FoodOrdering.Application.Common.Images;
using FoodOrdering.Application.Common.Text;
using Shouldly;

namespace FoodOrdering.Tests.Application;

public class SlugAndImageFormatTests
{
    [Theory]
    [InlineData("Butter Chicken", "butter-chicken")]
    [InlineData("  Chicken 65 (Dry)!! ", "chicken-65-dry")]
    [InlineData("Crème Brûlée", "creme-brulee")]
    [InlineData("Dal -- Makhani", "dal-makhani")]
    [InlineData("!!!", "item")]
    public void Slug_From(string input, string expected) => Slug.From(input).ShouldBe(expected);

    [Fact]
    public void Slug_IsTruncatedWithoutTrailingHyphen() =>
        Slug.From("aaaa bbbb", maxLength: 5).ShouldBe("aaaa");

    [Fact]
    public void ImageFormat_DetectsByContentOnly()
    {
        ImageFormat.DetectExtension([0xFF, 0xD8, 0xFF, 0xE0]).ShouldBe(".jpg");
        ImageFormat.DetectExtension([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]).ShouldBe(".png");
        ImageFormat.DetectExtension("RIFF\0\0\0\0WEBPVP8 "u8).ShouldBe(".webp");
        ImageFormat.DetectExtension("GIF89a"u8).ShouldBeNull();
        ImageFormat.DetectExtension("<svg xmlns="u8).ShouldBeNull();
        ImageFormat.DetectExtension([]).ShouldBeNull();
    }
}
