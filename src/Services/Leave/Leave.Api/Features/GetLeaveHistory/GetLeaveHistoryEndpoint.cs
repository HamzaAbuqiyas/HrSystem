using System.Security.Claims;
using Carter;
using Leave.Api.Common;

namespace Leave.Api.Features.GetLeaveHistory;

public class GetLeaveHistoryEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // GET /api/leaves?employeeId=...   (your own, or anyone's if you are a manager / admin)
        app.MapGet("/api/leaves", async (Guid employeeId, ClaimsPrincipal user, GetLeaveHistoryHandler handler, CancellationToken cancellationToken) =>
        {
            if (!user.CanActFor(employeeId))
                return Results.Forbid();

            return Results.Ok(await handler.HandleAsync(employeeId, cancellationToken));
        });
    }
}
