using Microsoft.AspNetCore.Http;

namespace BuildingBlocks.Http;

// TOKEN PROPAGATION: a service calls another service "as the person who clicked the button".
// It copies the caller's "Authorization: Bearer ..." header to the outgoing request,
// so the other service applies that person's permissions (not a super-user's).
public class ForwardTokenHandler(IHttpContextAccessor httpContextAccessor) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var header = httpContextAccessor.HttpContext?.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrEmpty(header))
            request.Headers.TryAddWithoutValidation("Authorization", header);
        return base.SendAsync(request, cancellationToken);
    }
}
