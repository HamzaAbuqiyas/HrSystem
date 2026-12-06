using Employees.Application.Common;
using Employees.Application.Data;
using Employees.Domain.ValueObjects;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Employees;

// Soft delete: we never remove the row, because other services will reference employees.
public class DeactivateEmployeeCommandHandler(IApplicationDbContext context) : IRequestHandler<DeactivateEmployeeCommand, OperationResult>
{
    public async Task<OperationResult> Handle(DeactivateEmployeeCommand request, CancellationToken cancellationToken)
    {
        var id = new EmployeeId(request.Id);

        var employee = await context.Employees.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (employee is null)
            return OperationResult.NotFound($"Employee {request.Id} was not found.");

        if (!employee.IsActive)
            return OperationResult.Success(); 

   
        if (await context.Employees.AnyAsync(e => e.ManagerId == id && e.IsActive, cancellationToken))
            return OperationResult.Conflict("This employee still manages active employees. Assign them a new manager first.");

        employee.Deactivate();
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult.Success();
    }
}
