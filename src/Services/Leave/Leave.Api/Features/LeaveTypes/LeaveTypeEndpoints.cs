using BuildingBlocks.Auth;
using Carter;
using Grpc.Core;
using Leave.Api.Common;
using LeavePolicy.Grpc;

namespace Leave.Api.Features.LeaveTypes;

public record LeaveTypeDto(string Name, int DaysPerYear, bool IsPaid, bool IsActive);
public record SaveLeaveTypeRequest(string Name, int DaysPerYear, bool IsPaid, bool IsActive);
public record WorkWeekRequest(List<DayOfWeek> WeekendDays);

// Leave types and the work week are DATA owned by LeavePolicy. These REST endpoints let the UI read/edit them
// (the browser can't speak gRPC; Leave calls LeavePolicy over gRPC behind them).
public class LeaveTypeEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // GET /api/leaves/types            -> active types (everyone: the "request leave" dropdown)
        // GET /api/leaves/types?all=true   -> also switched-off ones (admin settings page)
        app.MapGet("/api/leaves/types", async (bool? all, LeavePolicyProtoService.LeavePolicyProtoServiceClient leavePolicy, CancellationToken ct) =>
        {
            try
            {
                var list = await leavePolicy.GetEntitlementsAsync(new GetEntitlementsRequest { IncludeInactive = all == true }, cancellationToken: ct);
                return Results.Ok(list.Entitlements.Select(e => new LeaveTypeDto(e.LeaveType, e.DaysPerYear, e.IsPaid, e.IsActive)));
            }
            catch (RpcException ex) { return FromRpc(ex); }
        });

        app.MapPost("/api/leaves/types", async (SaveLeaveTypeRequest r, LeavePolicyProtoService.LeavePolicyProtoServiceClient leavePolicy, CancellationToken ct) =>
        {
            try
            {
                var e = await leavePolicy.CreateLeaveTypeAsync(new CreateLeaveTypeRequest { LeaveType = r.Name ?? "", DaysPerYear = r.DaysPerYear, IsPaid = r.IsPaid }, cancellationToken: ct);
                return Results.Created("/api/leaves/types", new LeaveTypeDto(e.LeaveType, e.DaysPerYear, e.IsPaid, e.IsActive));
            }
            catch (RpcException ex) { return FromRpc(ex); }
        }).RequireAuthorization(Policies.AdminOnly);

        app.MapPut("/api/leaves/types/{name}", async (string name, SaveLeaveTypeRequest r, LeavePolicyProtoService.LeavePolicyProtoServiceClient leavePolicy, CancellationToken ct) =>
        {
            try
            {
                var e = await leavePolicy.UpdateEntitlementAsync(new UpdateEntitlementRequest { LeaveType = name, DaysPerYear = r.DaysPerYear, IsPaid = r.IsPaid, IsActive = r.IsActive }, cancellationToken: ct);
                return Results.Ok(new LeaveTypeDto(e.LeaveType, e.DaysPerYear, e.IsPaid, e.IsActive));
            }
            catch (RpcException ex) { return FromRpc(ex); }
        }).RequireAuthorization(Policies.AdminOnly);

        // GET / PUT /api/leaves/work-week   -> the weekend days (PUT: admin)
        app.MapGet("/api/leaves/work-week", async (WorkCalendarService calendar, CancellationToken ct) =>
            Results.Ok(new { WeekendDays = (await calendar.GetYearAsync(DateTime.UtcNow.Year, ct)).WeekendDays.OrderBy(d => d) }));

        app.MapPut("/api/leaves/work-week", async (WorkWeekRequest r, LeavePolicyProtoService.LeavePolicyProtoServiceClient leavePolicy, WorkCalendarService calendar, CancellationToken ct) =>
        {
            try
            {
                var request = new SetWeekendDaysRequest();
                request.Days.AddRange(r.WeekendDays.Select(d => (int)d));
                await leavePolicy.SetWeekendDaysAsync(request, cancellationToken: ct);
                calendar.ForgetAround(DateTime.UtcNow.Year); // cached calendars are now wrong
                return Results.NoContent();
            }
            catch (RpcException ex) { return FromRpc(ex); }
        }).RequireAuthorization(Policies.AdminOnly);
    }

    private static IResult FromRpc(RpcException ex) => ex.StatusCode switch
    {
        StatusCode.InvalidArgument => Results.BadRequest(ex.Status.Detail),
        StatusCode.AlreadyExists => Results.Conflict(ex.Status.Detail),
        StatusCode.NotFound => Results.NotFound(ex.Status.Detail),
        _ => Results.Problem(ex.Status.Detail, statusCode: StatusCodes.Status503ServiceUnavailable)
    };
}
