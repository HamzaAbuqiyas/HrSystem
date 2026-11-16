using Microsoft.AspNetCore.Mvc;

namespace Leave.Api.Features.RejectLeave;

[ApiController]
[Route("api/leaves")]
public class RejectLeaveController : ControllerBase
{
    private readonly RejectLeaveHandler _handler;

    public RejectLeaveController(RejectLeaveHandler handler)
    {
        _handler = handler;
    }

    // POST /api/leaves/{id}/reject
    [HttpPost("{id:guid}/reject")]
    public async Task<IActionResult> RejectLeave(Guid id, CancellationToken cancellationToken)
    {
        var result = await _handler.HandleAsync(id, cancellationToken);

        if (result.Outcome == RejectLeaveOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.Outcome == RejectLeaveOutcome.NotPending)
        {
            return Conflict("This leave was already decided or cancelled.");
        }

        return NoContent();
    }
}
