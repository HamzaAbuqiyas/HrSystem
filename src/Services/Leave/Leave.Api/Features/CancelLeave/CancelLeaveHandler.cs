using Leave.Api.Data;
using Leave.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Leave.Api.Features.CancelLeave;

public class CancelLeaveHandler
{
    private readonly LeaveDbContext _context;

    public CancelLeaveHandler(LeaveDbContext context)
    {
        _context = context;
    }

    public async Task<CancelLeaveResult> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var leave = await _context.LeaveRequests.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (leave is null)
        {
            return new CancelLeaveResult(CancelLeaveOutcome.NotFound);
        }

        // Covers Approved, Rejected and Cancelled - only Pending can be cancelled
        if (leave.Status != LeaveStatus.Pending)
        {
            return new CancelLeaveResult(CancelLeaveOutcome.NotPending);
        }

        leave.Status = LeaveStatus.Cancelled;
        await _context.SaveChangesAsync(cancellationToken);

        return new CancelLeaveResult(CancelLeaveOutcome.Cancelled);
    }
}
