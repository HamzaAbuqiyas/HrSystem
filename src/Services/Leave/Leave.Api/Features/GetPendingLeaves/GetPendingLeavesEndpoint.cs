using System.Security.Claims;
using BuildingBlocks.Auth;
using Carter;

namespace Leave.Api.Features.GetPendingLeaves;

public class GetPendingLeavesEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // GET /api/leaves/pending  -> what I may decide: admins everything (except their own), managers their team.
        app.MapGet("/api/leaves/pending", (ClaimsPrincipal user, GetPendingLeavesHandler handler, CancellationToken cancellationToken) =>
                handler.HandleAsync(user, cancellationToken))
            .RequireAuthorization(Policies.ManagerOrAdmin);
    }
}
