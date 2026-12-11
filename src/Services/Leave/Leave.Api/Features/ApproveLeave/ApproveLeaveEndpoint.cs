using BuildingBlocks.Auth;
﻿using Carter;

namespace Leave.Api.Features.ApproveLeave
{
    public class ApproveLeaveEndpoint : ICarterModule
    {
        public void AddRoutes(IEndpointRouteBuilder app)
        {
        
            app.MapPost("/api/leaves/{id:guid}/approve", async (Guid id, System.Security.Claims.ClaimsPrincipal user, CancellationToken cancellationToken, ApproveLeaveHandler handler) =>
            {
                var result = await handler.HandleAsync(id, user, cancellationToken);

 
                if (result.Outcome == ApproveLeaveOutcome.NotFound)
                {
                    return Results.NotFound();
                }

                if (result.Outcome == ApproveLeaveOutcome.NotYourTeam)
                {
                    return Results.Problem("You can only decide leaves of your own team.", statusCode: StatusCodes.Status403Forbidden);
                }

                if (result.Outcome == ApproveLeaveOutcome.NotPending)
                {
                    return Results.Conflict("This leave was already decided or cancelled.");
                }

           
                return Results.NoContent();
            }).RequireAuthorization(Policies.ManagerOrAdmin); // only managers and admins decide
        }
    }
}
