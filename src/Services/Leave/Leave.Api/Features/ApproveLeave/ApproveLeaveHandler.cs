using BuildingBlocks.Messaging.Events;
using Leave.Api.Domain;
using Marten;
using MassTransit;

namespace Leave.Api.Features.ApproveLeave;

public class ApproveLeaveHandler
{
    private readonly IDocumentSession _session;
    private readonly IPublishEndpoint _publishEndpoint;

    public ApproveLeaveHandler(IDocumentSession session, IPublishEndpoint publishEndpoint) {
        _session = session;
        _publishEndpoint = publishEndpoint;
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

        // 📣 Saved first, then announced. If RabbitMQ is down right now, the message is lost:
        // Marten has no MassTransit Outbox (Employees has one, Phase 12).
        await _publishEndpoint.Publish(new LeaveApprovedIntegrationEvent(
            leave.Id, leave.EmployeeId, leave.Type.ToString(), leave.StartDate, leave.EndDate), cancellationToken);
       
        return new ApproveLeaveResult(ApproveLeaveOutcome.Approved);
    }
}
