using Leave.Api.Domain;
using Marten;



namespace Leave.Api.Features.RequestLeave;

public class RequestLeaveHandler
{
    private readonly IDocumentSession _session;

    public RequestLeaveHandler(IDocumentSession session)
    {
        _session = session;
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
        return new RequestLeaveResult(RequestLeaveOutcome.Created, leave);
    }
}
