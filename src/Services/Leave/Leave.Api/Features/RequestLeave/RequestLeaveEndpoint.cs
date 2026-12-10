using Carter;

namespace Leave.Api.Features.RequestLeave;

public class RequestLeaveEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // POST /api/leaves
        app.MapPost("/api/leaves", async (RequestLeaveRequest form, RequestLeaveHandler handler, CancellationToken cancellationToken) =>
        {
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

            // 201 + where to find it + the new leave
            return Results.Created($"/api/leaves/{answer.Leave!.Id}", answer.Leave);
        });
    }
}
