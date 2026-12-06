using Employees.Application.Common;
using Employees.Application.Data;
using Employees.Domain.ValueObjects;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Employees;

public class ReactivateEmployeeCommandHandler(IApplicationDbContext context) : IRequestHandler<ReactivateEmployeeCommand, OperationResult>
{
    public async Task<OperationResult> Handle(ReactivateEmployeeCommand request, CancellationToken cancellationToken)
    {
        var id = new EmployeeId(request.Id);

        var employee = await context.Employees.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (employee is null)
            return OperationResult.NotFound($"Employee {request.Id} was not found.");

        if (employee.IsActive)
            return OperationResult.Success(); // already active, nothing to do

        employee.Reactivate();
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult.Success();
    }
}
