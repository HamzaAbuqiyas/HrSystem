using Marten;
using Leave.Api.Domain;


namespace Leave.Api.Features.GetLeaveById;

public class GetLeaveByIdHandler
{
    private readonly  IQuerySession _session;

    public GetLeaveByIdHandler(IQuerySession session)
    {
        _session = session;
    }

 
    public async Task<LeaveRequest?> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var leave = await _session.Query<LeaveRequest>().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return leave;
    }
}
