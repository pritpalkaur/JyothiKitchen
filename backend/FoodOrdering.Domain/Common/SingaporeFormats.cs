using System.Text.RegularExpressions;

namespace FoodOrdering.Domain.Common;

/// <summary>Singapore-specific formats shared by domain guards and request validators.</summary>
public static partial class SingaporeFormats
{
    /// <summary>6-digit postal code, e.g. 560123.</summary>
    [GeneratedRegex(@"^\d{6}$")]
    public static partial Regex PostalCode();

    /// <summary>Normalised SG phone number: +65 followed by 8 digits starting with 3, 6, 8 or 9.</summary>
    [GeneratedRegex(@"^\+65[3689]\d{7}$")]
    public static partial Regex PhoneNumber();

    public static bool IsValidPostalCode(string? value) => value is not null && PostalCode().IsMatch(value);

    public static bool IsValidPhoneNumber(string? value) => value is not null && PhoneNumber().IsMatch(value);
}
