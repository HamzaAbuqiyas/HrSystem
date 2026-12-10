using BuildingBlocks.Messaging.Events;
using Grpc.Core;
using Leave.Api.Domain;
using LeavePolicy.Grpc;
using Marten;
using MassTransit;



namespace Leave.Api.Features.RequestLeave;

public class RequestLeaveHandler
{
    private readonly IDocumentSession _session;
    private readonly LeavePolicyProtoService.LeavePolicyProtoServiceClient _leavePolicy;
    private readonly IPublishEndpoint _publishEndpoint;

    public RequestLeaveHandler(IDocumentSession session, LeavePolicyProtoService.LeavePolicyProtoServiceClient leavePolicy, IPublishEndpoint publishEndpoint)
    {
        _session = session;
        _leavePolicy = leavePolicy;
        _publishEndpoint = publishEndpoint;
    }

  
    public bool validation(RequestLeaveRequest request)
    {
        if (request.EndDate >= request.StartDate)
        {
            return true;
        }

        return false;
    }


    public async Task<bool> HasOverLapAsync(RequestLeaveRequest request, CancellationToken cancellationToken)
    {
        return await _session.Query<LeaveRequest>().AnyAsync(l =>
            l.EmployeeId == request.EmployeeId                                       
            && (l.Status == LeaveStatus.Pending || l.Status == LeaveStatus.Approved)  
            && l.StartDate <= request.EndDate                                        
            && l.EndDate >= request.StartDate,                                       
            cancellationToken);
    }

    // Days already taken (approved) or waiting (pending) for this leave type, in the same year.
    public async Task<int> UsedDaysAsync(RequestLeaveRequest request, CancellationToken cancellationToken)
    {
        var yearStart = new DateOnly(request.StartDate.Year, 1, 1);
        var yearEnd = new DateOnly(request.StartDate.Year, 12, 31);

        var leaves = await _session.Query<LeaveRequest>().Where(l =>
            l.EmployeeId == request.EmployeeId
            && l.Type == request.Type
            && (l.Status == LeaveStatus.Pending || l.Status == LeaveStatus.Approved)
            && l.StartDate >= yearStart
            && l.StartDate <= yearEnd)
            .ToListAsync(cancellationToken);

        return leaves.Sum(l => l.Days);
    }

    public async Task<RequestLeaveResult> HandleAsync(RequestLeaveRequest request, CancellationToken cancellationToken)
    {
     
        if (!validation(request))
        {
            return new RequestLeaveResult(RequestLeaveOutcome.InvalidDates);
        }


        if (await HasOverLapAsync(request, cancellationToken))
        {
            return new RequestLeaveResult(RequestLeaveOutcome.Overlap);
        }

        // gRPC call to the LeavePolicy service: "how many days per year for this type?"
        // It looks like a normal method call, but it travels over the network (HTTP/2 + Protobuf).
        EntitlementModel entitlement;
        try
        {
            entitlement = await _leavePolicy.GetEntitlementAsync(
                new GetEntitlementRequest { LeaveType = request.Type.ToString() },
                cancellationToken: cancellationToken);
        }
        catch (RpcException ex) when (ex.StatusCode is StatusCode.Unavailable or StatusCode.DeadlineExceeded or StatusCode.Internal)
        {
            // Polly already retried. LeavePolicy is still down: say "try later" (503), don't crash (500).
            return new RequestLeaveResult(RequestLeaveOutcome.PolicyUnavailable,
                Message: "The leave policy service is unavailable. Please try again in a moment.");
        }

        var requestedDays = request.EndDate.DayNumber - request.StartDate.DayNumber + 1;
        var usedDays = await UsedDaysAsync(request, cancellationToken);
        var remainingDays = entitlement.DaysPerYear - usedDays;

        if (requestedDays > remainingDays)
        {
            return new RequestLeaveResult(RequestLeaveOutcome.NotEnoughDays,
                Message: $"Not enough {request.Type} days: requested {requestedDays}, remaining {remainingDays} of {entitlement.DaysPerYear}.");
        }

       
        var leave = new LeaveRequest
        {
            Id = Guid.NewGuid(),
            EmployeeId = request.EmployeeId,
            Type = request.Type,
            Reason = request.Reason.Trim(),
            StartDate = request.StartDate,
            EndDate = request.EndDate
        };

        leave.Status = LeaveStatus.Pending;
          _session.Store(leave);
           await _session.SaveChangesAsync(cancellationToken);

        // 📣 A manager may need to approve it: tell Notifications through RabbitMQ.
        await _publishEndpoint.Publish(new LeaveRequestedIntegrationEvent(
            leave.Id, leave.EmployeeId, leave.Type.ToString(), leave.StartDate, leave.EndDate), cancellationToken);
        return new RequestLeaveResult(RequestLeaveOutcome.Created, leave);
    }
}
