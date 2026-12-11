using System.Security.Claims;
using BuildingBlocks.Auth;
using BuildingBlocks.Http;
using Leave.Api.Domain;
using Marten;

namespace Leave.Api.Features.GetPendingLeaves;

// The approvals inbox in ONE query. Before: the UI loaded every employee, then asked Leave once PER employee
// (5,000 people = 5,000 HTTP calls for one page: the "N+1" problem the load test found).
public class GetPendingLeavesHandler(IQuerySession session, IEmployeeDirectory directory)
{
    public const int MaxRows = 500;

    public async Task<IReadOnlyList<LeaveRequest>> HandleAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var me = user.EmployeeId();
        var query = session.Query<LeaveRequest>().Where(l => l.Status == LeaveStatus.Pending);

        if (user.IsInRole(Roles.Admin))
        {
            if (me is { } myId) query = query.Where(l => l.EmployeeId != myId);    // never your own
        }
        else
        {
            // A manager: only their direct reports (one small call to Employees, filtered there in SQL).
            var team = me is { } managerId ? (await directory.GetDirectReportsAsync(managerId, cancellationToken)).ToArray() : [];
            if (team.Length == 0) return [];
            query = query.Where(l => l.EmployeeId.IsOneOf(team));                   // WHERE employee_id = ANY(...)
        }

        return await query.OrderBy(l => l.StartDate).Take(MaxRows).ToListAsync(cancellationToken);
    }
}
