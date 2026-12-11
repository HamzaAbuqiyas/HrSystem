using System.Security.Cryptography;
using Identity.Api.Data;
using Identity.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Identity.Api.Services;

public record IssuedRefreshToken(string Token, DateTime ExpiresAtUtc);

public class RefreshTokenService(IdentityContext db, IConfiguration configuration, TimeProvider clock, ILogger<RefreshTokenService> logger)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<IssuedRefreshToken> IssueAsync(string userId, CancellationToken ct)
    {
        // 64 random bytes from a CRYPTO random generator: impossible to guess (not Guid, not Random).
        var token = Base64UrlEncode(RandomNumberGenerator.GetBytes(64));
        var expires = Now.AddDays(configuration.GetValue("Jwt:RefreshTokenDays", 7));

        // Housekeeping: drop this user's expired tokens, so the table doesn't grow forever.
        await db.RefreshTokens.Where(t => t.UserId == userId && t.ExpiresAtUtc < Now).ExecuteDeleteAsync(ct);

        db.RefreshTokens.Add(new RefreshToken
        {
            Id = Guid.NewGuid(), UserId = userId, TokenHash = Hash(token), CreatedAtUtc = Now, ExpiresAtUtc = expires
        });
        await db.SaveChangesAsync(ct);

        return new IssuedRefreshToken(token, expires);
    }

    // ROTATION: a refresh token works ONCE. Using it revokes it and gives a new one.
    // Returns the user id, or null if the token is unknown / expired / already used.
    public async Task<(string UserId, IssuedRefreshToken NewToken)?> RotateAsync(string token, CancellationToken ct)
    {
        var stored = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == Hash(token), ct);
        if (stored is null)
            return null;

        if (stored.RevokedAtUtc is not null && stored.ReplacedByTokenHash is not null)
        {
            // REUSE of an old, already-rotated token: someone copied it (stolen).
            // Safest answer: log out this user everywhere.
            logger.LogWarning("Refresh token reuse detected for user {UserId}: revoking all their tokens", stored.UserId);
            await RevokeAllAsync(stored.UserId, ct);
            return null;
        }

        if (!stored.IsActive(Now))
            return null;

        var next = await IssueAsync(stored.UserId, ct);
        stored.RevokedAtUtc = Now;
        stored.ReplacedByTokenHash = Hash(next.Token);
        await db.SaveChangesAsync(ct);

        return (stored.UserId, next);
    }

    // Logout: this one token stops working.
    public async Task RevokeAsync(string token, CancellationToken ct)
    {
        var stored = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == Hash(token), ct);
        if (stored is { RevokedAtUtc: null })
        {
            stored.RevokedAtUtc = Now;
            await db.SaveChangesAsync(ct);
        }
    }

    public Task RevokeAllAsync(string userId, CancellationToken ct) =>
        db.RefreshTokens.Where(t => t.UserId == userId && t.RevokedAtUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAtUtc, Now), ct);

    // SHA-256 is enough here (the token is long and random; passwords need slow hashes, tokens don't).
    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)));

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
