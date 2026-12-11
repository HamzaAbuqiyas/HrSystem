namespace Identity.Api.Models;

// A long-lived "ticket" to get a NEW access token without typing the password again.
// We store only its HASH: if the database leaks, the tokens can't be used (same idea as passwords).
public class RefreshToken
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string TokenHash { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }        // used, logged out, or stolen
    public string? ReplacedByTokenHash { get; set; }   // rotation: which token replaced this one

    public bool IsActive(DateTime nowUtc) => RevokedAtUtc is null && ExpiresAtUtc > nowUtc;
}
