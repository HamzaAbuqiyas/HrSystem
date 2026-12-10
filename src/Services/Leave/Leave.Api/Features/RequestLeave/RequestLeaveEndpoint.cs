using System.Security.Claims;
using BuildingBlocks.Auth;
using Carter;

namespace Leave.Api.Features.RequestLeave;

public class RequestLeaveEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // POST /api/leaves   (any logged-in user: the fallback policy)
        app.MapPost("/api/leaves", async (RequestLeaveRequest form, ClaimsPrincipal user, RequestLeaveHandler handler, CancellationToken cancellationToken) =>
        {
            // A normal employee can only ask leave for THEMSELF (the employee_id inside their token).
            // Managers and admins can ask for anyone.
            var isManagerOrAdmin = user.IsInRole(Roles.Manager) || user.IsInRole(Roles.Admin);
            if (!isManagerOrAdmin && user.FindFirstValue(HrClaims.EmployeeId) != form.EmployeeId.ToString())
            {
                return Results.Forbid();
            }

            var answer = await handler.HandleAsync(form, cancellationToken);

            if (answer.Outcome == RequestLeaveOutcome.InvalidDates)
            {
                return Results.BadRequest("The end date can't be before the start date.");
            }

            if (answer.Outcome == RequestLeaveOutcome.Overlap)
            {
                return Results.Conflict("This employee already has a pending or approved leave on these dates.");
            }

            if (answer.Outcome == RequestLeaveOutcome.NotEnoughDays)
            {
                return Results.BadRequest(answer.Message);
            }

            if (answer.Outcome == RequestLeaveOutcome.PolicyUnavailable)
            {
                return Results.Problem(answer.Message, statusCode: StatusCodes.Status503ServiceUnavailable);
            }

            // 201 + where to find it + the new leave
            return Results.Created($"/api/leaves/{answer.Leave!.Id}", answer.Leave);
        });
    }
}
