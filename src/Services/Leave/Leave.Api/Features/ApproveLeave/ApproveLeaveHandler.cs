using Leave.Api.Domain;
using Marten;

namespace Leave.Api.Features.ApproveLeave;

public class ApproveLeaveHandler
{
    private readonly IDocumentSession _session;

    public ApproveLeaveHandler(IDocumentSession session) {
        _session = session;
    }

    public async Task<ApproveLeaveResult> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
     
        var leave = await _session.Query<LeaveRequest>().FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

   
        if (leave is null)
        {
            return new ApproveLeaveResult(ApproveLeaveOutcome.NotFound);
        }

        if (leave.Status != LeaveStatus.Pending)
        {
            return new ApproveLeaveResult(ApproveLeaveOutcome.NotPending);
        }

      
        leave.Status = LeaveStatus.Approved;
        _session.Store(leave);

        await _session.SaveChangesAsync(cancellationToken);

       
        return new ApproveLeaveResult(ApproveLeaveOutcome.Approved);
    }
}
