using Microsoft.AspNetCore.Mvc;

namespace Leave.Api.Features.GetLeaveById;

[ApiController]
[Route("api/leaves")]
public class GetLeaveByIdController : ControllerBase
{



    private readonly GetLeaveByIdHandler _handler;

    public GetLeaveByIdController(GetLeaveByIdHandler handler) { 
    _handler = handler;
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetLeaveById(Guid id, CancellationToken cancellationToken) { 
    var result = await _handler.HandleAsync(id, cancellationToken);

        if (result == null) { 
        return NotFound();
        }

        return Ok(result);
    }
}
