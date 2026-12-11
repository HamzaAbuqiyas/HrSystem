using System.Security.Claims;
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
        return Ok(employees.Select(HideSalaryIfNotAllowed));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var employee = await sender.Send(new GetEmployeeByIdQuery(id),cancellationToken);
        if (employee is null)
            return NotFound();

        return Ok(HideSalaryIfNotAllowed(employee));
    }

    // GET /api/employees/stats  -> numbers for the reports page (salaries inside: Admin only)
    [Authorize(Policy = Policies.AdminOnly)]
    [HttpGet("stats")]
    public async Task<IActionResult> GetStats(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetEmployeeStatsQuery(DateOnly.FromDateTime(DateTime.UtcNow)), cancellationToken));

    // GET /api/employees/org-chart  -> the company as a tree (who reports to whom)
    [HttpGet("org-chart")]
    public async Task<IActionResult> GetOrgChart(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetOrgChartQuery(), cancellationToken));

    [Authorize(Policy = Policies.AdminOnly)]
    [HttpPost]
    public async Task<IActionResult> Create(CreateEmployeeRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CreateEmployeeCommand(request.FirstName, request.LastName, request.Email, request.HireDate, request.DepartmentId, request.ManagerId,
            request.JobTitle, request.MonthlySalary, request.PhoneNumber, request.DateOfBirth), cancellationToken);

        return result.Status == OperationStatus.Success
            ? CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value)
            : Problem(statusCode: ToStatusCode(result.Status), detail: result.Error);
    }

    [Authorize(Policy = Policies.AdminOnly)]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateEmployeeRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new UpdateEmployeeCommand(id, request.FirstName, request.LastName, request.Email, request.HireDate, request.DepartmentId, request.ManagerId,
            request.JobTitle, request.MonthlySalary, request.PhoneNumber, request.DateOfBirth), cancellationToken);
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

    // Salary is private: only Admin, the Payroll/Notifications services (role Service) and the employee themself see it.
    private EmployeeDto HideSalaryIfNotAllowed(EmployeeDto employee)
    {
        var allowed = User.IsInRole(Roles.Admin)
                      || User.IsInRole(Roles.Service)
                      || User.FindFirstValue(HrClaims.EmployeeId) == employee.Id.ToString();

        return allowed ? employee : employee with { MonthlySalary = null };
    }

    private IActionResult ToActionResult(OperationResult result) =>
        result.Status == OperationStatus.Success
            ? NoContent()
            : Problem(statusCode: ToStatusCode(result.Status), detail: result.Error);

}
