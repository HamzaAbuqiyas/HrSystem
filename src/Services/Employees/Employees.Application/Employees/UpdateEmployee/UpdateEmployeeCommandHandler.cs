using Employees.Application.Common;
using Employees.Application.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Employees;

public class UpdateEmployeeCommandHandler(IApplicationDbContext context, EmployeeRules rules) : IRequestHandler<UpdateEmployeeCommand, OperationResult>
{
    public async Task<OperationResult> Handle(UpdateEmployeeCommand request, CancellationToken cancellationToken)
    {
        var employee = await context.Employees.FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

        if (employee is null)
            return OperationResult.NotFound($"Employee {request.Id} was not found.");

        var email = request.Email.Trim().ToLowerInvariant();

        var error = await rules.ValidateAsync(request.Id, email, request.DepartmentId, request.ManagerId, cancellationToken);

        if (error is not null)
            return error;

        employee.UpdateDetails(request.FirstName, request.LastName, email, request.HireDate, request.DepartmentId, request.ManagerId);

        await context.SaveChangesAsync(cancellationToken);

        return OperationResult.Success();
    }
}
