using Refit;

namespace Notifications.Worker.Clients;

public record LoginRequest(string Email, string Password);
public record TokenResponse(string AccessToken, DateTime ExpiresAtUtc);

// Refit client for the Identity service: Notifications logs in as a SERVICE account.
public interface IIdentityApi
{
    [Post("/api/auth/login")]
    Task<TokenResponse> LoginAsync([Body] LoginRequest request, CancellationToken cancellationToken = default);
}
