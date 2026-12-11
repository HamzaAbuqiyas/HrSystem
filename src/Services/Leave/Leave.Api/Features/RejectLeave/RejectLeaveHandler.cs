using System.Security.Claims;
using BuildingBlocks.Http;
using BuildingBlocks.Messaging.Events;
using Leave.Api.Common.Outbox;
using Leave.Api.Domain;
using Marten;

namespace Leave.Api.Features.RejectLeave;

public class RejectLeaveHandler(IDocumentSession session, IEmployeeDirectory directory)
{
    public async Task<RejectLeaveResult> HandleAsync(Guid id, ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var leave = await session.Query<LeaveRequest>().FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
        if (leave is null) return new RejectLeaveResult(RejectLeaveOutcome.NotFound);
        if (leave.Status != LeaveStatus.Pending) return new RejectLeaveResult(RejectLeaveOutcome.NotPending);

        if (!await directory.CanDecideForAsync(user, leave.EmployeeId, cancellationToken))
            return new RejectLeaveResult(RejectLeaveOutcome.NotYourTeam);

        leave.Status = LeaveStatus.Rejected;
        session.Store(leave);
        session.PublishLater(new LeaveRejectedIntegrationEvent(leave.Id, leave.EmployeeId, leave.Type, leave.StartDate, leave.EndDate));
        await session.SaveChangesAsync(cancellationToken); // leave + outbox message together

        return new RejectLeaveResult(RejectLeaveOutcome.Rejected);
    }
}
