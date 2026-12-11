using BuildingBlocks.Auth;
using Carter;
using Leave.Api.Common;
using Leave.Api.Domain;
using Marten;

namespace Leave.Api.Features.GetPayrollSummary;

// What Payroll needs from Leave for one month:
// how many working days the month has, and how many APPROVED UNPAID days each employee took in it.
public record UnpaidDays(Guid EmployeeId, int Days);
public record PayrollSummary(int Year, int Month, int WorkingDays, IReadOnlyList<UnpaidDays> Unpaid);

public class GetPayrollSummaryHandler(IQuerySession session, WorkCalendarService workCalendar,
    LeavePolicy.Grpc.LeavePolicyProtoService.LeavePolicyProtoServiceClient leavePolicy)
{
    public async Task<PayrollSummary> HandleAsync(int year, int month, CancellationToken cancellationToken)
    {
        var first = new DateOnly(year, month, 1);
        var last = first.AddMonths(1).AddDays(-1);

        // Which types are UNPAID is data (the IsPaid flag in LeavePolicy), not a hard-coded "Unpaid".
        var unpaidTypes = (await leavePolicy.GetEntitlementsAsync(new LeavePolicy.Grpc.GetEntitlementsRequest { IncludeInactive = true }, cancellationToken: cancellationToken))
            .Entitlements.Where(e => !e.IsPaid).Select(e => e.LeaveType).ToList();

        var leaves = await session.Query<LeaveRequest>()
            .Where(l => unpaidTypes.Contains(l.Type) && l.Status == LeaveStatus.Approved
                        && l.StartDate <= last && l.EndDate >= first)
            .ToListAsync(cancellationToken);

        // A leave can cross two months: only count the part INSIDE this month.
        var unpaid = new Dictionary<Guid, int>();
        foreach (var leave in leaves)
        {
            var from = leave.StartDate > first ? leave.StartDate : first;
            var to = leave.EndDate < last ? leave.EndDate : last;
            unpaid[leave.EmployeeId] = unpaid.GetValueOrDefault(leave.EmployeeId)
                                       + await workCalendar.CountWorkingDaysAsync(from, to, cancellationToken);
        }

        var workingDays = await workCalendar.CountWorkingDaysAsync(first, last, cancellationToken);
        return new PayrollSummary(year, month, workingDays, unpaid.Select(u => new UnpaidDays(u.Key, u.Value)).ToList());
    }
}

public class GetPayrollSummaryEndpoint : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // GET /api/leaves/payroll-summary?year=2027&month=3   (Admin: Payroll forwards the admin's token)
        app.MapGet("/api/leaves/payroll-summary", async (int year, int month, GetPayrollSummaryHandler handler, CancellationToken ct) =>
        {
            if (month is < 1 or > 12 || year is < 2000 or > 2100)
                return Results.BadRequest("Invalid year or month.");

            return Results.Ok(await handler.HandleAsync(year, month, ct));
        }).RequireAuthorization(Policies.AdminOnly);
    }
}
