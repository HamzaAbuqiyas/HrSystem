using Employees.Application.Common;
using Employees.Application.Departments;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Employees.Api.Controllers;

[ApiController]
[Route("api/departments")]
public class DepartmentsController(DepartmentService service, ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        
        var departments = await sender.Send(new GetDepartmentsQuery(), cancellationToken);
        return Ok(departments);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var department = await sender.Send(new GetDepartmentByIdQuery(id), cancellationToken);

        if (department == null) {
            return NotFound();
        }

        return Ok(department);
     }

    [HttpPost]
    public async Task<IActionResult> Create(CreateDepartmentRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CreateDepartmentCommand(request.Name), cancellationToken);

        return result.Status switch
        {
            OperationStatus.Success => CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value),
            _ => Problem(statusCode: ToStatusCode(result.Status), detail: result.Error)
        };
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateDepartmentRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new UpdateDepartmentCommand(id, request.Name), cancellationToken);

        return result.Status == OperationStatus.Success
            ? NoContent()
            : Problem(statusCode: ToStatusCode(result.Status), detail: result.Error);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteDepartmentCommand(id), cancellationToken);

        return result.Status == OperationStatus.Success
            ? NoContent()
            : Problem(statusCode: ToStatusCode(result.Status), detail: result.Error);
    }

    private static int ToStatusCode(OperationStatus status) => status switch
    {
        OperationStatus.NotFound => StatusCodes.Status404NotFound,
        OperationStatus.Conflict => StatusCodes.Status409Conflict,
        OperationStatus.Invalid => StatusCodes.Status400BadRequest,
        _ => StatusCodes.Status500InternalServerError
    };
}
