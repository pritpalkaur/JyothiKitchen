using FoodOrdering.Domain.Common;
using Shouldly;

namespace FoodOrdering.Tests.Domain;

public class MoneyTests
{
    [Theory]
    [InlineData(109.00, 9.00)]   // 109 × 9/109
    [InlineData(19.90, 1.64)]    // 1.6431…
    [InlineData(5.45, 0.45)]
    [InlineData(0, 0)]
    public void GstPortion_ExtractsGstFromInclusiveAmount(decimal gross, decimal expected) =>
        Money.GstPortion(gross, 0.09m).ShouldBe(expected);

    [Theory]
    [InlineData(1.005, 1.01)]
    [InlineData(1.004, 1.00)]
    [InlineData(2.675, 2.68)]
    public void Round_UsesCommercialRounding(decimal value, decimal expected) =>
        Money.Round(value).ShouldBe(expected);
}
