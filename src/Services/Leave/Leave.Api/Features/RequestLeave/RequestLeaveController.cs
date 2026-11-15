using Microsoft.AspNetCore.Mvc;

namespace Leave.Api.Features.RequestLeave;

[ApiController]
[Route("api/leaves")]
public class RequestLeaveController : ControllerBase
{
    private readonly RequestLeaveHandler requestLeaveHandler;

    public RequestLeaveController(RequestLeaveHandler request)
    {
        requestLeaveHandler = request;
    }

    [HttpPost]
    public async Task<IActionResult> CreateLeaveRequest(RequestLeaveRequest form, CancellationToken cancellationToken)
    {

        var answer = await requestLeaveHandler.HandleAsync(form, cancellationToken);

     
        if (answer.Outcome == RequestLeaveOutcome.InvalidDates)
        {
            return BadRequest("The end date can't be before the start date.");
        }

        if (answer.Outcome == RequestLeaveOutcome.Overlap)
        {
            return Conflict("This employee already has a pending or approved leave on these dates.");
        }

        return Created($"/api/leaves/{answer.Leave!.Id}", answer.Leave);
    }
}
