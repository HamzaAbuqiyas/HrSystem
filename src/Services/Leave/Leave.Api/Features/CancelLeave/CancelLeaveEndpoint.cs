using System.Security.Claims;
using Carter;

namespace Leave.Api.Features.CancelLeave;

public class CancelLeaveEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/leaves/{id:guid}/cancel", async (Guid id, ClaimsPrincipal user, CancelLeaveHandler handler, CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(id, user, cancellationToken);

            return result.Outcome switch
            {
                CancelLeaveOutcome.NotFound => Results.NotFound(),
                CancelLeaveOutcome.Forbidden => Results.Forbid(),
                CancelLeaveOutcome.NotPending => Results.Conflict("Only pending leaves can be cancelled."),
                _ => Results.NoContent()
            };
        });
    }
}
