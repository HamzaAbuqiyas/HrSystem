using Azure.Core;
using Employees.Application.Common;
using Employees.Application.Employees;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Employees.Api.Controllers;

[ApiController]
[Route("api/employees")]
public class EmployeesController(EmployeeService service, ISender sender) : ControllerBase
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

    [HttpPost]
    public async Task<IActionResult> Create(CreateEmployeeRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CreateEmployeeCommand(request.FirstName, request.LastName, request.Email, request.HireDate, request.DepartmentId, request.ManagerId), cancellationToken);

        return result.Status == OperationStatus.Success
            ? CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value)
            : Problem(statusCode: ToStatusCode(result.Status), detail: result.Error);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateEmployeeRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new UpdateEmployeeCommand(id, request.FirstName, request.LastName, request.Email, request.HireDate, request.DepartmentId, request.ManagerId), cancellationToken);
        return ToActionResult(result);
    }

    // DELETE does a SOFT delete: the employee is deactivated, never removed.
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeactivateEmployeeCommand(id), cancellationToken);
        return ToActionResult(result);
    }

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

    private static int ToStatusCode(OperationStatus status) => status switch
    {
        OperationStatus.NotFound => StatusCodes.Status404NotFound,
        OperationStatus.Conflict => StatusCodes.Status409Conflict,
        OperationStatus.Invalid => StatusCodes.Status400BadRequest,
        _ => StatusCodes.Status500InternalServerError
    };
}
