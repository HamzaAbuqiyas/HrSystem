using Leave.Api.Data;
using Leave.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Leave.Api.Features.ApproveLeave;

public class ApproveLeaveHandler
{
    private readonly LeaveDbContext _context;

    public ApproveLeaveHandler(LeaveDbContext context) { 
    _context = context;
    }

    public async Task<ApproveLeaveResult> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
     
        var leave = await _context.LeaveRequests.FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

   
        if (leave is null)
        {
            return new ApproveLeaveResult(ApproveLeaveOutcome.NotFound);
        }

        if (leave.Status != LeaveStatus.Pending)
        {
            return new ApproveLeaveResult(ApproveLeaveOutcome.NotPending);
        }

      
        leave.Status = LeaveStatus.Approved;

        await _context.SaveChangesAsync(cancellationToken);

       
        return new ApproveLeaveResult(ApproveLeaveOutcome.Approved);
    }
}
