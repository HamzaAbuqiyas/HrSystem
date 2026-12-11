using Carter;

namespace Leave.Api.Features.GetLeaveCalendar;

public class GetLeaveCalendarEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // GET /api/leaves/calendar?from=2027-07-01&to=2027-07-31   (any logged-in user: it's the team calendar)
        app.MapGet("/api/leaves/calendar", async (DateOnly from, DateOnly to, GetLeaveCalendarHandler handler, CancellationToken cancellationToken) =>
        {
            if (to < from || to.DayNumber - from.DayNumber > 366)
                return Results.BadRequest("'to' must be after 'from', and the range at most one year.");

            return Results.Ok(await handler.HandleAsync(from, to, cancellationToken));
        });
    }
}
