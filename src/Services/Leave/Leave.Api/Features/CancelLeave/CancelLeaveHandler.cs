using Leave.Api.Domain;
using Marten;

namespace Leave.Api.Features.CancelLeave;

public class CancelLeaveHandler
{
    private readonly IDocumentSession _session;

    public CancelLeaveHandler(IDocumentSession session)
    {
        _session = session;
    }

    public async Task<CancelLeaveResult> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var leave = await _session.Query<LeaveRequest>().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (leave is null)
        {
            return new CancelLeaveResult(CancelLeaveOutcome.NotFound);
        }

    
        if (leave.Status != LeaveStatus.Pending)
        {
            return new CancelLeaveResult(CancelLeaveOutcome.NotPending);
        }

        leave.Status = LeaveStatus.Cancelled;
        _session.Store(leave);
        await _session.SaveChangesAsync(cancellationToken);

        return new CancelLeaveResult(CancelLeaveOutcome.Cancelled);
    }
}
