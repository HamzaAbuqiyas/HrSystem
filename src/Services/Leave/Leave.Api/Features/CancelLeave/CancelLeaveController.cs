using Microsoft.AspNetCore.Mvc;

namespace Leave.Api.Features.CancelLeave;

[ApiController]
[Route("api/leaves")]
public class CancelLeaveController : ControllerBase
{
    private readonly CancelLeaveHandler _handler;

    public CancelLeaveController(CancelLeaveHandler handler)
    {
        _handler = handler;
    }

    // POST /api/leaves/{id}/cancel
    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> CancelLeaveRequest(Guid id, CancellationToken cancellationToken)
    {
        var result = await _handler.HandleAsync(id, cancellationToken);

        if (result.Outcome == CancelLeaveOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.Outcome == CancelLeaveOutcome.NotPending)
        {
            return Conflict("Only pending leaves can be cancelled.");
        }

        return NoContent();
    }
}
