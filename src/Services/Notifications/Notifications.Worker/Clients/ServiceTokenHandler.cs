using System.Net.Http.Headers;

namespace Notifications.Worker.Clients;

// A DelegatingHandler sits INSIDE the HttpClient pipeline, before the request leaves.
// It adds "Authorization: Bearer <token>" to every call to the Employees API.
// The token is cached and only renewed when it is about to expire.
public class ServiceTokenHandler(IIdentityApi identityApi, IConfiguration configuration) : DelegatingHandler
{
    private static readonly SemaphoreSlim Lock = new(1, 1);
    private static TokenResponse? _token;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await GetTokenAsync(cancellationToken);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await base.SendAsync(request, cancellationToken);
    }

    private async Task<string> GetTokenAsync(CancellationToken cancellationToken)
    {
        if (_token is not null && _token.ExpiresAtUtc > DateTime.UtcNow.AddMinutes(1))
            return _token.AccessToken;

        await Lock.WaitAsync(cancellationToken); // only one login at a time
        try
        {
            if (_token is null || _token.ExpiresAtUtc <= DateTime.UtcNow.AddMinutes(1))
            {
                _token = await identityApi.LoginAsync(new LoginRequest(
                    configuration["ServiceAccount:Email"]!,
                    configuration["ServiceAccount:Password"]!), cancellationToken);
            }
            return _token.AccessToken;
        }
        finally
        {
            Lock.Release();
        }
    }
}
