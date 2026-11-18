using Leave.Api.Data;
using Leave.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Leave.Api.Features.GetLeaveById;

public class GetLeaveByIdHandler
{
    private readonly LeaveDbContext _context;

    public GetLeaveByIdHandler(LeaveDbContext context)
    {
        _context = context;
    }

    // Returns the leave, or null if it doesn't exist (the controller turns null into 404)
    public async Task<LeaveRequest?> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var leave = await _context.LeaveRequests.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return leave;
    }
}
