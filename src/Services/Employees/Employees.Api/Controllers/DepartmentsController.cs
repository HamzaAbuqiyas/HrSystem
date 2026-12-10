using BuildingBlocks.Auth;
using Microsoft.AspNetCore.Authorization;
using Employees.Application.Common;
using Employees.Application.Departments;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using static Employees.Api.Common.StatusCodeMapper; // ToStatusCode(...)

namespace Employees.Api.Controllers;

[ApiController]
[Authorize] // every action needs a valid token; writes need the Admin role (below)
[Route("api/departments")]
public class DepartmentsController(ISender sender) : ControllerBase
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

    [Authorize(Policy = Policies.AdminOnly)]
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

    [Authorize(Policy = Policies.AdminOnly)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateDepartmentRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new UpdateDepartmentCommand(id, request.Name), cancellationToken);

        return result.Status == OperationStatus.Success
            ? NoContent()
            : Problem(statusCode: ToStatusCode(result.Status), detail: result.Error);
    }

    [Authorize(Policy = Policies.AdminOnly)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteDepartmentCommand(id), cancellationToken);

        return result.Status == OperationStatus.Success
            ? NoContent()
            : Problem(statusCode: ToStatusCode(result.Status), detail: result.Error);
    }

}
