using FoodOrdering.Domain.Common;

namespace FoodOrdering.Application.Common.Validation;

/// <summary>Accepts common ways people type SG numbers and returns the canonical +65XXXXXXXX form.</summary>
public static class PhoneNumberNormalizer
{
    private static readonly char[] Separators = [' ', '-', '(', ')', '.'];

    /// <returns>Normalised number, or null if the input is not a valid Singapore number.</returns>
    public static string? Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;

        var cleaned = string.Concat(input.Trim().Where(c => !Separators.Contains(c)));
        string local;
        if (cleaned.StartsWith("+65", StringComparison.Ordinal)) local = cleaned[3..];
        else if (cleaned.StartsWith("0065", StringComparison.Ordinal)) local = cleaned[4..];
        else if (cleaned.Length == 10 && cleaned.StartsWith("65", StringComparison.Ordinal)) local = cleaned[2..];
        else local = cleaned;

        var candidate = "+65" + local;
        return SingaporeFormats.IsValidPhoneNumber(candidate) ? candidate : null;
    }
}
