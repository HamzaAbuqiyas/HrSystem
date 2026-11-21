using Leave.Api.Domain;
using Marten;

namespace Leave.Api.Features.RejectLeave;

public class RejectLeaveHandler
{
    private readonly IDocumentSession _session;   // read + write Marten session

    public RejectLeaveHandler(IDocumentSession session)
    {
        _session = session;
    }

    public async Task<RejectLeaveResult> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var leave = await _session.Query<LeaveRequest>().FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

        if (leave is null)
        {
            return new RejectLeaveResult(RejectLeaveOutcome.NotFound);
        }

        if (leave.Status != LeaveStatus.Pending)
        {
            return new RejectLeaveResult(RejectLeaveOutcome.NotPending);
        }

        leave.Status = LeaveStatus.Rejected;
        _session.Store(leave); 
        await _session.SaveChangesAsync(cancellationToken);

        return new RejectLeaveResult(RejectLeaveOutcome.Rejected);
    }
}
