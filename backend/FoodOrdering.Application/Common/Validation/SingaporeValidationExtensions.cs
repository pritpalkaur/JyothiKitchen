using FluentValidation;
using FoodOrdering.Domain.Common;

namespace FoodOrdering.Application.Common.Validation;

public static class SingaporeValidationExtensions
{
    /// <summary>Valid Singapore number in any common format (e.g. "9123 4567", "+65 9123-4567").</summary>
    public static IRuleBuilderOptions<T, string?> SingaporePhoneNumber<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(v => PhoneNumberNormalizer.Normalize(v) is not null)
            .WithErrorCode("invalid_phone")
            .WithMessage("Enter a valid Singapore phone number, e.g. 9123 4567.");

    /// <summary>6-digit Singapore postal code.</summary>
    public static IRuleBuilderOptions<T, string?> SingaporePostalCode<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(v => SingaporeFormats.IsValidPostalCode(v?.Trim()))
            .WithErrorCode("invalid_postal_code")
            .WithMessage("Enter a valid 6-digit Singapore postal code.");
}
