using System.Security.Claims;
using FoodOrdering.Api.Common;
using FoodOrdering.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FoodOrdering.Api.Controllers;

/// <summary>
/// JWT sign-in. The short-lived access token is returned in the body (send it as
/// <c>Authorization: Bearer …</c>); the refresh token is set as an HttpOnly, Secure, SameSite=Strict
/// cookie scoped to this controller's path, so scripts can never read it.
/// </summary>
[Route(ApiRoutes.V1 + "/auth")]
public sealed class AuthController(IAuthService auth) : ApiControllerBase
{
    public const string RefreshCookieName = "jk_refresh";
    private const string CookiePath = "/" + ApiRoutes.V1 + "/auth";

    public sealed record AuthResponse(string AccessToken, DateTime ExpiresAtUtc, AuthUserDto User);

    /// <summary>Sign in with email and password.</summary>
    /// <response code="200">Signed in; refresh cookie set.</response>
    /// <response code="401">Wrong email or password (<c>invalid_credentials</c>) or locked out (<c>account_locked</c>).</response>
    /// <response code="429">Too many attempts.</response>
    [HttpPost("login")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await auth.LoginAsync(request, cancellationToken);
        if (result.IsFailure) return ProblemFor(result.Error);
        return Issue(result.Value);
    }

    /// <summary>Get a new access token using the refresh cookie. The refresh token is rotated.</summary>
    /// <response code="200">New access token; refresh cookie replaced.</response>
    /// <response code="401">Missing, expired or revoked refresh token.</response>
    [HttpPost("refresh")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Refresh(CancellationToken cancellationToken)
    {
        if (!Request.Cookies.TryGetValue(RefreshCookieName, out var token) || string.IsNullOrEmpty(token))
            return ProblemFor(AuthErrors.InvalidRefreshToken);

        var result = await auth.RefreshAsync(token, cancellationToken);
        if (result.IsFailure)
        {
            ClearCookie();
            return ProblemFor(result.Error);
        }

        return Issue(result.Value);
    }

    /// <summary>Sign out: revokes the refresh token and clears the cookie.</summary>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (Request.Cookies.TryGetValue(RefreshCookieName, out var token) && !string.IsNullOrEmpty(token))
            await auth.LogoutAsync(token, cancellationToken);

        ClearCookie();
        return NoContent();
    }

    /// <summary>The signed-in user, from the access token.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(AuthUserDto), StatusCodes.Status200OK)]
    public ActionResult<AuthUserDto> Me() => new AuthUserDto(
        User.FindFirstValue("sub") ?? string.Empty,
        User.FindFirstValue("email") ?? string.Empty,
        User.FindFirstValue("name") ?? string.Empty,
        User.FindAll("role").Select(c => c.Value).ToList());

    private AuthResponse Issue(AuthTokens tokens)
    {
        Response.Cookies.Append(RefreshCookieName, tokens.RefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = CookiePath,
            Expires = tokens.RefreshTokenExpiresAtUtc,
            IsEssential = true,
        });
        Response.Headers.CacheControl = "no-store";
        return new AuthResponse(tokens.AccessToken, tokens.AccessTokenExpiresAtUtc, tokens.User);
    }

    private void ClearCookie() =>
        Response.Cookies.Delete(RefreshCookieName, new CookieOptions
        {
            HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Path = CookiePath,
        });
}
