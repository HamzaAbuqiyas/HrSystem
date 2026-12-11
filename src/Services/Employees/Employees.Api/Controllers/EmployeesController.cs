using Microsoft.Extensions.Caching.Memory;
using System.Security.Claims;
using BuildingBlocks.Auth;
using Microsoft.AspNetCore.Authorization;
using Employees.Application.Common;
using Employees.Application.Employees;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using static Employees.Api.Common.StatusCodeMapper; // ToStatusCode(...)

namespace Employees.Api.Controllers;

public record LookupRequest(List<Guid> Ids);

[ApiController]
[Authorize] // every action needs a valid token; writes need the Admin role (below)
[Route("api/employees")]
public class EmployeesController(ISender sender) : ControllerBase
{

    // ?managerId=... -> only that manager's direct reports (filtered in SQL). Without it: everybody (admin pickers, payroll).
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool includeInactive, [FromQuery] Guid? managerId, CancellationToken cancellationToken)
    {
        var employees = await sender.Send(new GetEmployeesQuery(includeInactive, managerId), cancellationToken);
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

    // GET /api/employees/page?search=&departmentId=&page=1&pageSize=25  -> one page + the total (the Employees screen)
    [HttpGet("page")]
    public async Task<IActionResult> GetPage([FromQuery] string? search, [FromQuery] Guid? departmentId, [FromQuery] bool includeInactive,
        CancellationToken cancellationToken, [FromQuery] int page = 1, [FromQuery] int pageSize = 25)
    {
        var result = await sender.Send(new GetEmployeesPageQuery(search, departmentId, includeInactive, page, pageSize), cancellationToken);
        return Ok(result with { Items = result.Items.Select(HideSalaryIfNotAllowed).ToList() });
    }

    // GET /api/employees/celebrations  -> the next birthdays + work anniversaries (dashboard of EVERY user).
    // Same answer for everybody and it changes once a day: cached in memory for 10 minutes = 1 query per 10 min, not per visit.
    [HttpGet("celebrations")]
    public async Task<IActionResult> GetCelebrations([FromServices] IMemoryCache cache, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var result = await cache.GetOrCreateAsync($"celebrations:{today:yyyy-MM-dd}", entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
            return sender.Send(new GetCelebrationsQuery(today, Days: 14, Take: 12), cancellationToken);
        });
        return Ok(result);
    }

    // POST /api/employees/lookup  { ids: [...] }  -> names for just these people (max 500). POST: 500 ids don't fit in a URL.
    [HttpPost("lookup")]
    public async Task<IActionResult> Lookup(LookupRequest request, CancellationToken cancellationToken) =>
        request.Ids is null || request.Ids.Count > LookupEmployeesQueryHandler.MaxIds
            ? BadRequest($"Send between 0 and {LookupEmployeesQueryHandler.MaxIds} ids.")
            : Ok(await sender.Send(new LookupEmployeesQuery(request.Ids), cancellationToken));

    // GET /api/employees/org-chart?managerId=  -> ONE level (top, or one manager's reports) with how many report to each.
    [HttpGet("org-chart")]
    public async Task<IActionResult> GetOrgChart([FromQuery] Guid? managerId, CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetOrgChartQuery(managerId), cancellationToken));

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
