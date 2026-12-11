using BuildingBlocks.Auth;
using Carter;
using Grpc.Core;
using Leave.Api.Common;
using LeavePolicy.Grpc;

namespace Leave.Api.Features.PublicHolidays;

public record AddHolidayRequest(DateOnly Date, string Name);

// The browser can't speak gRPC to LeavePolicy, so Leave offers these REST endpoints and calls gRPC behind them.
public class PublicHolidayEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // GET /api/leaves/holidays?year=2027
        app.MapGet("/api/leaves/holidays", async (int? year, WorkCalendarService calendar, CancellationToken ct) =>
        {
            var y = await calendar.GetYearAsync(year ?? DateTime.UtcNow.Year, ct);
            return Results.Ok(y.Holidays.OrderBy(h => h.Key).Select(h => new { Date = h.Key, Name = h.Value }));
        });

        // POST /api/leaves/holidays   (Admin)
        app.MapPost("/api/leaves/holidays", async (AddHolidayRequest request, LeavePolicyProtoService.LeavePolicyProtoServiceClient leavePolicy,
            WorkCalendarService calendar, CancellationToken ct) =>
        {
            try
            {
                var added = await leavePolicy.AddPublicHolidayAsync(
                    new AddPublicHolidayRequest { Date = request.Date.ToString("yyyy-MM-dd"), Name = request.Name ?? "" }, cancellationToken: ct);
                calendar.Forget(request.Date.Year);
                return Results.Created($"/api/leaves/holidays?year={request.Date.Year}", added);
            }
            catch (RpcException ex) { return FromRpc(ex); }
        }).RequireAuthorization(Policies.AdminOnly);

        // DELETE /api/leaves/holidays/2027-05-25   (Admin)
        app.MapDelete("/api/leaves/holidays/{date}", async (DateOnly date, LeavePolicyProtoService.LeavePolicyProtoServiceClient leavePolicy,
            WorkCalendarService calendar, CancellationToken ct) =>
        {
            try
            {
                await leavePolicy.RemovePublicHolidayAsync(new RemovePublicHolidayRequest { Date = date.ToString("yyyy-MM-dd") }, cancellationToken: ct);
                calendar.Forget(date.Year);
                return Results.NoContent();
            }
            catch (RpcException ex) { return FromRpc(ex); }
        }).RequireAuthorization(Policies.AdminOnly);
    }

    // gRPC status -> HTTP status.
    private static IResult FromRpc(RpcException ex) => ex.StatusCode switch
    {
        StatusCode.InvalidArgument => Results.BadRequest(ex.Status.Detail),
        StatusCode.AlreadyExists => Results.Conflict(ex.Status.Detail),
        StatusCode.NotFound => Results.NotFound(ex.Status.Detail),
        _ => Results.Problem(ex.Status.Detail, statusCode: StatusCodes.Status503ServiceUnavailable)
    };
}
