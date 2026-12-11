using Leave.Api.Domain;
using LeavePolicy.Grpc;
using Marten;

namespace Leave.Api.Features.GetLeaveBalance;

public record LeaveBalance(string LeaveType, int Entitled, int Used, int Pending, int Remaining);

// "How many days do I have left this year?" for every leave type.
public class GetLeaveBalanceHandler(IQuerySession session, LeavePolicyProtoService.LeavePolicyProtoServiceClient leavePolicy)
{
    public async Task<IReadOnlyList<LeaveBalance>> HandleAsync(Guid employeeId, int year, CancellationToken cancellationToken)
    {
        var entitlements = await leavePolicy.GetEntitlementsAsync(new GetEntitlementsRequest(), cancellationToken: cancellationToken);

        var yearStart = new DateOnly(year, 1, 1);
        var yearEnd = new DateOnly(year, 12, 31);
        var leaves = await session.Query<LeaveRequest>()
            .Where(l => l.EmployeeId == employeeId
                        && (l.Status == LeaveStatus.Pending || l.Status == LeaveStatus.Approved)
                        && l.StartDate >= yearStart && l.StartDate <= yearEnd)
            .ToListAsync(cancellationToken);

        return entitlements.Entitlements.Select(e =>
        {
            var ofType = leaves.Where(l => l.Type.ToString() == e.LeaveType).ToList();
            var used = ofType.Where(l => l.Status == LeaveStatus.Approved).Sum(l => l.Days);
            var pending = ofType.Where(l => l.Status == LeaveStatus.Pending).Sum(l => l.Days);
            return new LeaveBalance(e.LeaveType, e.DaysPerYear, used, pending, e.DaysPerYear - used - pending);
        }).ToList();
    }
}
