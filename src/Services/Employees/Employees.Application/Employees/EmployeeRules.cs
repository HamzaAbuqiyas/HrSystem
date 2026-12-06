using Employees.Application.Common;
using Employees.Application.Data;
using Employees.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Employees;

// The business rules shared by CreateEmployee and UpdateEmployee (one home, like EmployeeMappings).
public class EmployeeRules(IApplicationDbContext context)
{
    // Returns null when everything is OK, otherwise the first problem found.
    public async Task<OperationResult?> ValidateAsync(
        EmployeeId? employeeId, string email, Guid departmentId, EmployeeId? managerId, CancellationToken cancellationToken)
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
}
