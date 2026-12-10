using BuildingBlocks.Auth;
﻿using Carter;
using Microsoft.AspNetCore.Mvc;
namespace Leave.Api.Features.RejectLeave
{
    public class RejectLeaveEndpoint : ICarterModule
    {
        public void AddRoutes(IEndpointRouteBuilder app)
        {
            app.MapPost("/api/leaves/{id:guid}/reject", async(Guid id, RejectLeaveHandler handler, CancellationToken cancellationToken)=>{
                var result = await handler.HandleAsync(id, cancellationToken);

                if (result.Outcome==RejectLeaveOutcome.NotFound) {
                    return Results.NotFound("not found");
                }

                if (result.Outcome == RejectLeaveOutcome.NotPending) {
                    return Results.Conflict();
                }

                return Results.NoContent();
            }).RequireAuthorization(Policies.ManagerOrAdmin); // only managers and admins decide
        }
    }
}
