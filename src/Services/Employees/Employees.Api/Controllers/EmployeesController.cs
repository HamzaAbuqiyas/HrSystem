using BuildingBlocks.Auth;
using Microsoft.AspNetCore.Authorization;
using Employees.Application.Common;
using Employees.Application.Employees;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using static Employees.Api.Common.StatusCodeMapper; // ToStatusCode(...)

namespace Employees.Api.Controllers;

[ApiController]
[Authorize] // every action needs a valid token; writes need the Admin role (below)
[Route("api/employees")]
public class EmployeesController(ISender sender) : ControllerBase
{

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool includeInactive, CancellationToken cancellationToken)
    {
        var employees = await sender.Send(new GetEmployeesQuery(includeInactive), cancellationToken);
        return Ok(employees);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var employee = await sender.Send(new GetEmployeeByIdQuery(id),cancellationToken);
        if (employee is null)
            return NotFound();

        return Ok(employee);
    }

    [Authorize(Policy = Policies.AdminOnly)]
    [HttpPost]
    public async Task<IActionResult> Create(CreateEmployeeRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CreateEmployeeCommand(request.FirstName, request.LastName, request.Email, request.HireDate, request.DepartmentId, request.ManagerId), cancellationToken);

        return result.Status == OperationStatus.Success
            ? CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value)
            : Problem(statusCode: ToStatusCode(result.Status), detail: result.Error);
    }

    [Authorize(Policy = Policies.AdminOnly)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateEmployeeRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new UpdateEmployeeCommand(id, request.FirstName, request.LastName, request.Email, request.HireDate, request.DepartmentId, request.ManagerId), cancellationToken);
        return ToActionResult(result);
    }

    // DELETE does a SOFT delete: the employee is deactivated, never removed.
    [Authorize(Policy = Policies.AdminOnly)]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeactivateEmployeeCommand(id), cancellationToken);
        return ToActionResult(result);
    }

    [Authorize(Policy = Policies.AdminOnly)]
    [HttpPost("{id:guid}/reactivate")]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ReactivateEmployeeCommand(id), cancellationToken);
        return ToActionResult(result);
    }

    private IActionResult ToActionResult(OperationResult result) =>
        result.Status == OperationStatus.Success
            ? NoContent()
            : Problem(statusCode: ToStatusCode(result.Status), detail: result.Error);

}
