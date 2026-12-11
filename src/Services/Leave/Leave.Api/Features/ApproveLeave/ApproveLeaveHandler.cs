using System.Security.Claims;
using BuildingBlocks.Http;
using BuildingBlocks.Messaging.Events;
using Leave.Api.Common.Outbox;
using Leave.Api.Domain;
using Marten;

namespace Leave.Api.Features.ApproveLeave;

public class ApproveLeaveHandler(IDocumentSession session, IEmployeeDirectory directory)
{
    public async Task<ApproveLeaveResult> HandleAsync(Guid id, ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var leave = await session.Query<LeaveRequest>().FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
        if (leave is null) return new ApproveLeaveResult(ApproveLeaveOutcome.NotFound);
        if (leave.Status != LeaveStatus.Pending) return new ApproveLeaveResult(ApproveLeaveOutcome.NotPending);

        // Being a Manager is not enough: you must be THIS employee's manager (admins: anyone; nobody: themselves).
        if (!await directory.CanDecideForAsync(user, leave.EmployeeId, cancellationToken))
            return new ApproveLeaveResult(ApproveLeaveOutcome.NotYourTeam);

        leave.Status = LeaveStatus.Approved;
        session.Store(leave);
        // 📣 Saved in the outbox, in the SAME transaction as the leave (see Common/Outbox).
        session.PublishLater(new LeaveApprovedIntegrationEvent(leave.Id, leave.EmployeeId, leave.Type, leave.StartDate, leave.EndDate));
        await session.SaveChangesAsync(cancellationToken);

        return new ApproveLeaveResult(ApproveLeaveOutcome.Approved);
    }
}
