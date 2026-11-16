using Microsoft.AspNetCore.Mvc;

namespace Leave.Api.Features.ApproveLeave;

[ApiController]
[Route("api/leaves")]
public class ApproveLeaveController : ControllerBase
{
    private readonly ApproveLeaveHandler _handler;

    public ApproveLeaveController(ApproveLeaveHandler handler)
    {
        _handler = handler;
    }


    [HttpPost("{id:guid}/approve")]
    public async Task<IActionResult> ApproveLeave(Guid id, CancellationToken cancellationToken)
    {
        var result = await _handler.HandleAsync(id, cancellationToken);

        if (result.Outcome == ApproveLeaveOutcome.NotFound)
        {
            return NotFound();
        }

        if (result.Outcome == ApproveLeaveOutcome.NotPending)
        {
            return Conflict("This leave was already decided or cancelled.");
        }

      
        return NoContent();
    }
}
