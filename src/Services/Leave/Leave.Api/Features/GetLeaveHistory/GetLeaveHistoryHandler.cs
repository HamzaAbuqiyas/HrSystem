using Leave.Api.Domain;
using Marten;

namespace Leave.Api.Features.GetLeaveHistory;

public class GetLeaveHistoryHandler
{
    private readonly IQuerySession _session;   

    public GetLeaveHistoryHandler(IQuerySession session)
    {
        _session = session;
    }

    public async Task<IReadOnlyList<LeaveRequest>> HandleAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        return await _session.Query<LeaveRequest>()
            .Where(l => l.EmployeeId == employeeId)
            .OrderByDescending(l => l.StartDate)
            .ToListAsync(cancellationToken);
    }
}
