using Employees.Application.Common;
using Employees.Application.Data;
using Employees.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Employees;

public class EmployeeService(IApplicationDbContext context)
{
    public async Task<List<EmployeeDto>> GetAllAsync(bool includeInactive, CancellationToken cancellationToken)
    {
        var query = context.Employees.AsQueryable();

        // Soft delete: deactivated employees are hidden unless the caller asks for them.
        if (!includeInactive)
            query = query.Where(e => e.IsActive);

        return await query
            .OrderBy(e => e.LastName).ThenBy(e => e.FirstName)
            .Select(ToDto)
            .ToListAsync(cancellationToken);
    }

    public async Task<EmployeeDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await context.Employees
            .Where(e => e.Id == id)
            .Select(ToDto)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<OperationResult<EmployeeDto>> CreateAsync(CreateEmployeeRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var error = await ValidateAsync(employeeId: null, email, request.DepartmentId, request.ManagerId, cancellationToken);
        if (error is not null)
            return new OperationResult<EmployeeDto>(error.Status, Error: error.Error);

        var employee = new Employee
        {
            Id = Guid.NewGuid(),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = email,
            HireDate = request.HireDate,
            DepartmentId = request.DepartmentId,
            ManagerId = request.ManagerId
        };

        context.Employees.Add(employee);
        await context.SaveChangesAsync(cancellationToken);

        var dto = await GetByIdAsync(employee.Id, cancellationToken);
        return OperationResult<EmployeeDto>.Success(dto!);
    }

    public async Task<OperationResult> UpdateAsync(Guid id, UpdateEmployeeRequest request, CancellationToken cancellationToken)
    {
        var employee = await context.Employees.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (employee is null)
            return OperationResult.NotFound($"Employee {id} was not found.");

        var email = request.Email.Trim().ToLowerInvariant();

        var error = await ValidateAsync(id, email, request.DepartmentId, request.ManagerId, cancellationToken);
        if (error is not null)
            return error;

        employee.FirstName = request.FirstName.Trim();
        employee.LastName = request.LastName.Trim();
        employee.Email = email;
        employee.HireDate = request.HireDate;
        employee.DepartmentId = request.DepartmentId;
        employee.ManagerId = request.ManagerId;

        await context.SaveChangesAsync(cancellationToken);
        return OperationResult.Success();
    }

    // Soft delete: we never remove the row, because other services will reference employees.
    public async Task<OperationResult> DeactivateAsync(Guid id, CancellationToken cancellationToken)
    {
        var employee = await context.Employees.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (employee is null)
            return OperationResult.NotFound($"Employee {id} was not found.");

        if (!employee.IsActive)
            return OperationResult.Success(); // already deactivated, nothing to do

        if (await context.Employees.AnyAsync(e => e.ManagerId == id && e.IsActive, cancellationToken))
            return OperationResult.Conflict("This employee still manages active employees. Assign them a new manager first.");

        employee.IsActive = false;
        await context.SaveChangesAsync(cancellationToken);
        return OperationResult.Success();
    }

    public async Task<OperationResult> ReactivateAsync(Guid id, CancellationToken cancellationToken)
    {
        var employee = await context.Employees.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
        if (employee is null)
            return OperationResult.NotFound($"Employee {id} was not found.");

        employee.IsActive = true;
        await context.SaveChangesAsync(cancellationToken);
        return OperationResult.Success();
    }

    // The business rules shared by Create and Update. Returns null when everything is OK.
    private async Task<OperationResult?> ValidateAsync(
        Guid? employeeId, string email, Guid departmentId, Guid? managerId, CancellationToken cancellationToken)
    {
        if (await context.Employees.AnyAsync(e => e.Email == email && e.Id != employeeId, cancellationToken))
            return OperationResult.Conflict($"An employee with email '{email}' already exists.");

        if (!await context.Departments.AnyAsync(d => d.Id == departmentId, cancellationToken))
            return OperationResult.Invalid($"Department {departmentId} does not exist.");

        if (managerId is null)
            return null; // no manager (e.g. the CEO) is allowed

        if (managerId == employeeId)
            return OperationResult.Invalid("An employee cannot be their own manager.");

        var managerIsActive = await context.Employees
            .Where(e => e.Id == managerId)
            .Select(e => (bool?)e.IsActive)
            .FirstOrDefaultAsync(cancellationToken);

        if (managerIsActive is null)
            return OperationResult.Invalid($"Manager {managerId} does not exist.");
        if (managerIsActive == false)
            return OperationResult.Invalid("The manager is deactivated.");

        // No loops: walk up the chain from the new manager. If we meet this employee,
        // the change would make A manage B and B manage A (directly or further up).
        if (employeeId is not null)
        {
            var current = managerId;
            while (current is not null)
            {
                if (current == employeeId)
                    return OperationResult.Invalid("This manager change would create a loop in the hierarchy.");

                current = await context.Employees
                    .Where(e => e.Id == current)
                    .Select(e => e.ManagerId)
                    .FirstOrDefaultAsync(cancellationToken);
            }
        }

        return null;
    }

    // One mapping used by every query. EF Core turns it into a single SQL SELECT with JOINs.
    private static readonly System.Linq.Expressions.Expression<Func<Employee, EmployeeDto>> ToDto = e =>
        new EmployeeDto(
            e.Id,
            e.FirstName,
            e.LastName,
            e.Email,
            e.HireDate,
            e.IsActive,
            e.DepartmentId,
            e.Department.Name,
            e.ManagerId,
            e.Manager == null ? null : e.Manager.FirstName + " " + e.Manager.LastName);
}
