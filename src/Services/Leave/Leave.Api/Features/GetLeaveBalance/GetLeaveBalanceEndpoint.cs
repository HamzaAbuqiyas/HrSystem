using System.Security.Claims;
using Carter;
using Leave.Api.Common;

namespace Leave.Api.Features.GetLeaveBalance;

public class GetLeaveBalanceEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // GET /api/leaves/balance?employeeId=...&year=2027
        app.MapGet("/api/leaves/balance", async (Guid employeeId, int? year, ClaimsPrincipal user, GetLeaveBalanceHandler handler, CancellationToken cancellationToken) =>
        {
            if (!user.CanActFor(employeeId))
                return Results.Forbid();

            return Results.Ok(await handler.HandleAsync(employeeId, year ?? DateTime.UtcNow.Year, cancellationToken));
        });
    }
}
