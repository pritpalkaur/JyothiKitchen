using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using FoodOrdering.Application.Auth;
using FoodOrdering.Application.Common.Results;
using FoodOrdering.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FoodOrdering.Infrastructure.Identity;

internal sealed class AuthService(
    UserManager<ApplicationUser> users,
    AppDbContext db,
    IOptions<JwtOptions> jwtOptions,
    TimeProvider timeProvider,
    ILogger<AuthService> logger) : IAuthService
{
    private readonly JwtOptions _jwt = jwtOptions.Value;

    public async Task<Result<AuthTokens>> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            logger.LogWarning("Login failed: unknown email");
            return AuthErrors.InvalidCredentials;
        }

        if (await users.IsLockedOutAsync(user))
        {
            logger.LogWarning("Login refused: user {UserId} is locked out", user.Id);
            return AuthErrors.LockedOut;
        }

        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            await users.AccessFailedAsync(user);
            logger.LogWarning("Login failed: wrong password for user {UserId}", user.Id);
            return await users.IsLockedOutAsync(user) ? AuthErrors.LockedOut : AuthErrors.InvalidCredentials;
        }

        await users.ResetAccessFailedCountAsync(user);
        logger.LogInformation("User {UserId} signed in", user.Id);
        return await IssueAsync(user, replacing: null, cancellationToken);
    }

    public async Task<Result<AuthTokens>> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var now = Now;
        var hash = Hash(refreshToken);
        var stored = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);
        if (stored is null) return AuthErrors.InvalidRefreshToken;

        if (stored.RevokedAtUtc is not null)
        {
            // A rotated-out token was used again: someone may have stolen it. End every session for this user.
            logger.LogWarning("Refresh token reuse detected for user {UserId}; revoking all sessions", stored.UserId);
            await RevokeAllAsync(stored.UserId, now, cancellationToken);
            return AuthErrors.InvalidRefreshToken;
        }

        if (stored.ExpiresAtUtc <= now) return AuthErrors.InvalidRefreshToken;

        var user = await users.FindByIdAsync(stored.UserId);
        if (user is null || await users.IsLockedOutAsync(user)) return AuthErrors.InvalidRefreshToken;

        return await IssueAsync(user, replacing: stored, cancellationToken);
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var hash = Hash(refreshToken);
        var stored = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);
        if (stored is { RevokedAtUtc: null })
        {
            stored.RevokedAtUtc = Now;
            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("User {UserId} signed out", stored.UserId);
        }
    }

    private DateTime Now => timeProvider.GetUtcNow().UtcDateTime;

    private async Task<AuthTokens> IssueAsync(ApplicationUser user, RefreshToken? replacing, CancellationToken cancellationToken)
    {
        var now = Now;
        var roles = (await users.GetRolesAsync(user)).Order().ToList();

        var accessExpires = now.AddMinutes(_jwt.AccessTokenMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Name, user.FullName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
        };
        claims.AddRange(roles.Select(r => new Claim("role", r)));

        var accessToken = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = _jwt.Issuer,
            Audience = _jwt.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now,
            NotBefore = now,
            Expires = accessExpires,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key)), SecurityAlgorithms.HmacSha256),
        });

        var refreshToken = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(64));
        var refreshHash = Hash(refreshToken);
        var refreshExpires = now.AddDays(_jwt.RefreshTokenDays);

        if (replacing is not null)
        {
            replacing.RevokedAtUtc = now;
            replacing.ReplacedByHash = refreshHash;
        }

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshHash,
            CreatedAtUtc = now,
            ExpiresAtUtc = refreshExpires,
        });

        // Housekeeping: drop this user's tokens that expired more than a day ago.
        var cutoff = now.AddDays(-1);
        db.RefreshTokens.RemoveRange(
            await db.RefreshTokens.Where(t => t.UserId == user.Id && t.ExpiresAtUtc < cutoff).ToListAsync(cancellationToken));

        await db.SaveChangesAsync(cancellationToken);

        return new AuthTokens(accessToken, accessExpires, refreshToken, refreshExpires,
            new AuthUserDto(user.Id, user.Email ?? string.Empty, user.FullName, roles));
    }

    private async Task RevokeAllAsync(string userId, DateTime now, CancellationToken cancellationToken)
    {
        var active = await db.RefreshTokens.Where(t => t.UserId == userId && t.RevokedAtUtc == null).ToListAsync(cancellationToken);
        foreach (var token in active) token.RevokedAtUtc = now;
        await db.SaveChangesAsync(cancellationToken);
    }

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
