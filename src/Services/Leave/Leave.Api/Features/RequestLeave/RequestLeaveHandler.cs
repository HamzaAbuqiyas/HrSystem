using Leave.Api.Data;
using Leave.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Leave.Api.Features.RequestLeave;

public class RequestLeaveHandler
{
    private readonly LeaveDbContext _context;

    public RequestLeaveHandler(LeaveDbContext context)
    {
        _context = context;
    }

    // Rule: the end date can't be before the start date (same day = one-day leave, allowed)
    public bool validation(RequestLeaveRequest request)
    {
        if (request.EndDate >= request.StartDate)
        {
            return true;
        }

        return false;
    }

    // Rule: no overlapping leave. Blocked only if a saved leave is ALL of these:
    public async Task<bool> HasOverLapAsync(RequestLeaveRequest request, CancellationToken cancellationToken)
    {
        return await _context.LeaveRequests.AnyAsync(l =>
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

        _context.LeaveRequests.Add(leave);
        await _context.SaveChangesAsync(cancellationToken);

        return new RequestLeaveResult(RequestLeaveOutcome.Created, leave);
    }
}
