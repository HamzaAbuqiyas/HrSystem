using Leave.Api.Data;
using Leave.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Leave.Api.Features.RejectLeave;

public class RejectLeaveHandler
{
    private readonly LeaveDbContext _context;

    public RejectLeaveHandler(LeaveDbContext context)
    {
        _context = context;
    }

    public async Task<RejectLeaveResult> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var leave = await _context.LeaveRequests.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

        if (leave is null)
        {
            return new RejectLeaveResult(RejectLeaveOutcome.NotFound);
        }

        if (leave.Status != LeaveStatus.Pending)
        {
            return new RejectLeaveResult(RejectLeaveOutcome.NotPending);
        }

        leave.Status = LeaveStatus.Rejected;
        await _context.SaveChangesAsync(cancellationToken);

        return new RejectLeaveResult(RejectLeaveOutcome.Rejected);
    }
}
