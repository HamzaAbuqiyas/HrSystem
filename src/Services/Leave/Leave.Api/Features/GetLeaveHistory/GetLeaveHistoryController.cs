using Leave.Api.Domain;
using Microsoft.AspNetCore.Mvc;

namespace Leave.Api.Features.GetLeaveHistory;

[ApiController]
[Route("api/leaves")]
public class GetLeaveHistoryController : ControllerBase
{

    private readonly GetLeaveHistoryHandler _handler;

    public GetLeaveHistoryController(GetLeaveHistoryHandler handler) { 
    _handler = handler;
    }

    [HttpGet]
    public async Task<IActionResult> GetLeaveHistory(Guid employeeId, CancellationToken cancellationToken) { 
    
    var result = await _handler.HandleAsync(employeeId, cancellationToken);

        return Ok(result);
    }
}
