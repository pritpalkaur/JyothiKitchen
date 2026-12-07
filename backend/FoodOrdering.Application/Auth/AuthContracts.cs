using FluentValidation;
using FoodOrdering.Application.Common.Results;

namespace FoodOrdering.Application.Auth;

/// <summary>Role names used in JWT "role" claims and authorization policies.</summary>
public static class Roles
{
    public const string Admin = "Admin";
}

public sealed record LoginRequest(string Email, string Password);

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(128);
    }
}

public sealed record AuthUserDto(string Id, string Email, string FullName, IReadOnlyList<string> Roles);

/// <summary>
/// Result of a login or refresh. The API returns the access token in the body and puts the
/// refresh token in an HttpOnly cookie, so the browser's scripts never see it.
/// </summary>
public sealed record AuthTokens(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    AuthUserDto User);

/// <summary>Login, refresh-token rotation and logout. Implemented with ASP.NET Core Identity in Infrastructure.</summary>
public interface IAuthService
{
    Task<Result<AuthTokens>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Exchanges a refresh token for a new pair. The old token is revoked (rotation); presenting an
    /// already-revoked token is treated as theft and revokes every token for that user.
    /// </summary>
    Task<Result<AuthTokens>> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default);

    /// <summary>Revokes the refresh token, if it exists. Always succeeds.</summary>
    Task LogoutAsync(string refreshToken, CancellationToken cancellationToken = default);
}

public static class AuthErrors
{
    public static readonly Error InvalidCredentials =
        Error.Unauthorized("invalid_credentials", "Email or password is incorrect.");

    public static readonly Error LockedOut =
        Error.Unauthorized("account_locked", "Too many failed attempts. Try again in a few minutes.");

    public static readonly Error InvalidRefreshToken =
        Error.Unauthorized("invalid_refresh_token", "Your session has expired. Please sign in again.");
}
