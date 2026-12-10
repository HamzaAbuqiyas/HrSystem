using BuildingBlocks.Messaging.Events;
using Leave.Api.Domain;
using Marten;
using MassTransit;

namespace Leave.Api.Features.RejectLeave;

public class RejectLeaveHandler
{
    private readonly IDocumentSession _session;   // read + write Marten session
    private readonly IPublishEndpoint _publishEndpoint;

    public RejectLeaveHandler(IDocumentSession session, IPublishEndpoint publishEndpoint)
    {
        _session = session;
        _publishEndpoint = publishEndpoint;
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

        // 📣 Tell the other services (Notifications) through RabbitMQ.
        await _publishEndpoint.Publish(new LeaveRejectedIntegrationEvent(
            leave.Id, leave.EmployeeId, leave.Type.ToString(), leave.StartDate, leave.EndDate), cancellationToken);

        return new RejectLeaveResult(RejectLeaveOutcome.Rejected);
    }
}
