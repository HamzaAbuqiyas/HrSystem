using BuildingBlocks.Auth;
using Carter;
using Leave.Api.Domain;
using Marten;

namespace Leave.Api.Features.GetLeaveStats;

// Numbers for the reports page: APPROVED leave days per month and type, plus today's situation.
// Days is keyed by leave type NAME: a type an admin adds tomorrow shows up here with no code change.
public record MonthLeaveDays(int Month, Dictionary<string, int> Days);
public record LeaveStats(int Year, int PendingRequests, int OnLeaveToday, IReadOnlyList<string> Types, IReadOnlyList<MonthLeaveDays> ByMonth);

public class GetLeaveStatsHandler(IQuerySession session, LeavePolicy.Grpc.LeavePolicyProtoService.LeavePolicyProtoServiceClient leavePolicy)
{
    public async Task<LeaveStats> HandleAsync(int year, DateOnly today, CancellationToken cancellationToken)
    {
        var yearStart = new DateOnly(year, 1, 1);
        var yearEnd = new DateOnly(year, 12, 31);

        var approved = await session.Query<LeaveRequest>()
            .Where(l => l.Status == LeaveStatus.Approved && l.StartDate >= yearStart && l.StartDate <= yearEnd)
            .ToListAsync(cancellationToken);
        var pending = await session.Query<LeaveRequest>().CountAsync(l => l.Status == LeaveStatus.Pending, cancellationToken);
        var onLeaveToday = await session.Query<LeaveRequest>()
            .CountAsync(l => l.Status == LeaveStatus.Approved && l.StartDate <= today && l.EndDate >= today, cancellationToken);

        // The types come from the database (incl. switched-off ones that still have leaves this year).
        var configured = (await leavePolicy.GetEntitlementsAsync(new LeavePolicy.Grpc.GetEntitlementsRequest { IncludeInactive = true }, cancellationToken: cancellationToken))
            .Entitlements.Select(e => e.LeaveType);
        var types = configured.Concat(approved.Select(l => l.Type)).Distinct().ToList();

        // A leave is counted in the month it STARTS (simple, and good enough for a yearly overview).
        var byMonth = Enumerable.Range(1, 12)
            .Select(m => new MonthLeaveDays(m, types.ToDictionary(t => t, t => approved.Where(l => l.StartDate.Month == m && l.Type == t).Sum(l => l.Days))))
            .ToList();

        return new LeaveStats(year, pending, onLeaveToday, types, byMonth);
    }
}

public class GetLeaveStatsEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // GET /api/leaves/stats?year=2026   (managers and admins)
        app.MapGet("/api/leaves/stats", async (int? year, GetLeaveStatsHandler handler, CancellationToken ct) =>
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            return Results.Ok(await handler.HandleAsync(year ?? today.Year, today, ct));
        }).RequireAuthorization(Policies.ManagerOrAdmin);
    }
}
