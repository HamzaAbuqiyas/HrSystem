using Employees.Application.Common;
using Employees.Application.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Employees;

// Soft delete: we never remove the row, because other services will reference employees.
public class DeactivateEmployeeCommandHandler(IApplicationDbContext context) : IRequestHandler<DeactivateEmployeeCommand, OperationResult>
{
    public async Task<OperationResult> Handle(DeactivateEmployeeCommand request, CancellationToken cancellationToken)
    {
        var employee = await context.Employees.FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

        if (employee is null)
            return OperationResult.NotFound($"Employee {request.Id} was not found.");

        if (!employee.IsActive)
            return OperationResult.Success(); // already deactivated, nothing to do

        // Does anyone active still report to this employee?
        if (await context.Employees.AnyAsync(e => e.ManagerId == request.Id && e.IsActive, cancellationToken))
            return OperationResult.Conflict("This employee still manages active employees. Assign them a new manager first.");

        employee.IsActive = false;
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult.Success();
    }
}
