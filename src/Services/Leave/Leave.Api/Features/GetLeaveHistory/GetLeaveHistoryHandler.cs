using Leave.Api.Data;
using Leave.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Leave.Api.Features.GetLeaveHistory;

public class GetLeaveHistoryHandler
{
    private readonly LeaveDbContext _context;

    public GetLeaveHistoryHandler(LeaveDbContext context)
    {
        _context = context;
    }

    public async Task<List<LeaveRequest>> HandleAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        return await _context.LeaveRequests
            .Where(l => l.EmployeeId == employeeId)     // 1. only this employee's leaves
            .OrderByDescending(l => l.StartDate)        // 2. newest first
            .ToListAsync(cancellationToken);            // 3. run the query, give back a list (empty if none)
    }
}
