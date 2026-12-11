using BuildingBlocks.Auth;
using Carter;
using Leave.Api.Domain;
using Marten;

namespace Leave.Api.Features.GetLeaveStats;

// Numbers for the reports page: APPROVED leave days per month and type, plus today's situation.
public record MonthLeaveDays(int Month, int Annual, int Sick, int Unpaid);
public record LeaveStats(int Year, int PendingRequests, int OnLeaveToday, IReadOnlyList<MonthLeaveDays> ByMonth);

public class GetLeaveStatsHandler(IQuerySession session)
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

        // A leave is counted in the month it STARTS (simple, and good enough for a yearly overview).
        int Days(int month, LeaveType type) =>
            approved.Where(l => l.StartDate.Month == month && l.Type == type).Sum(l => l.Days);

        var byMonth = Enumerable.Range(1, 12)
            .Select(m => new MonthLeaveDays(m, Days(m, LeaveType.Annual), Days(m, LeaveType.Sick), Days(m, LeaveType.Unpaid)))
            .ToList();

        return new LeaveStats(year, pending, onLeaveToday, byMonth);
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
