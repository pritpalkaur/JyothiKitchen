using System.ComponentModel.DataAnnotations;
using System.Text;

namespace FoodOrdering.Infrastructure.Identity;

/// <summary>Bound from the "Jwt" configuration section. <see cref="Key"/> must come from user-secrets or the environment.</summary>
public sealed class JwtOptions : IValidatableObject
{
    public const string SectionName = "Jwt";

    [Required] public string Issuer { get; set; } = "JyothiKitchen";
    [Required] public string Audience { get; set; } = "JyothiKitchen";

    /// <summary>HMAC-SHA256 signing key; at least 32 bytes.</summary>
    [Required] public string Key { get; set; } = string.Empty;

    [Range(1, 60)] public int AccessTokenMinutes { get; set; } = 15;
    [Range(1, 90)] public int RefreshTokenDays { get; set; } = 7;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Encoding.UTF8.GetByteCount(Key) < 32)
            yield return new ValidationResult(
                "Jwt:Key must be at least 32 bytes. Set it with: dotnet user-secrets set \"Jwt:Key\" \"<long random value>\"",
                [nameof(Key)]);
    }
}

/// <summary>Bound from "AdminSeed": the first admin account, created on startup in Development if it does not exist.</summary>
public sealed class AdminSeedOptions
{
    public const string SectionName = "AdminSeed";

    public string? Email { get; set; }
    public string? Password { get; set; }
    public string FullName { get; set; } = "Store Admin";
}
