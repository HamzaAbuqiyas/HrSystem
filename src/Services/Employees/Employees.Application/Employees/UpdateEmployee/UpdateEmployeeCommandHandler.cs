using Employees.Application.Common;
using Employees.Application.Data;
using Employees.Domain.ValueObjects;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Employees;

public class UpdateEmployeeCommandHandler(IApplicationDbContext context, EmployeeRules rules) : IRequestHandler<UpdateEmployeeCommand, OperationResult>
{
    public async Task<OperationResult> Handle(UpdateEmployeeCommand request, CancellationToken cancellationToken)
    {
        var id = new EmployeeId(request.Id);
        var managerId = EmployeeId.From(request.ManagerId);

        var employee = await context.Employees.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (employee is null)
            return OperationResult.NotFound($"Employee {request.Id} was not found.");

        var email = request.Email.Trim().ToLowerInvariant();

        var error = await rules.ValidateAsync(id, email, request.DepartmentId, managerId, cancellationToken);

        if (error is not null)
            return error;

        employee.UpdateDetails(request.FirstName, request.LastName, email, request.HireDate, request.DepartmentId, managerId,
            request.JobTitle, request.MonthlySalary, request.PhoneNumber, request.DateOfBirth);

        await context.SaveChangesAsync(cancellationToken);

        return OperationResult.Success();
    }
}
