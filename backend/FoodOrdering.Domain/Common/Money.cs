namespace FoodOrdering.Domain.Common;

public static class Money
{
    /// <summary>Rounds to cents using commercial rounding (0.005 → 0.01).</summary>
    public static decimal Round(decimal amount) => Math.Round(amount, 2, MidpointRounding.AwayFromZero);

    /// <summary>
    /// GST portion contained in a GST-inclusive amount: amount × rate / (1 + rate).
    /// With 9% GST this is amount × 9/109.
    /// </summary>
    public static decimal GstPortion(decimal grossAmount, decimal gstRate)
    {
        if (gstRate < 0) throw new ArgumentOutOfRangeException(nameof(gstRate));
        return Round(grossAmount * gstRate / (1 + gstRate));
    }
}
