using System.Security.Claims;
using Leave.Api.Common;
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

    public async Task<CancelLeaveResult> HandleAsync(Guid id, ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var leave = await _session.Query<LeaveRequest>().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (leave is null)
        {
            return new CancelLeaveResult(CancelLeaveOutcome.NotFound);
        }

        // Only the owner (or a manager / admin) can cancel it.
        if (!user.CanActFor(leave.EmployeeId))
        {
            return new CancelLeaveResult(CancelLeaveOutcome.Forbidden);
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
