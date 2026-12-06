using Employees.Application.Common;
using Employees.Application.Data;
using Employees.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Employees;

public class CreateEmployeeCommandHandler(IApplicationDbContext context, EmployeeRules rules) : IRequestHandler<CreateEmployeeCommand, OperationResult<EmployeeDto>>
{
    public async Task<OperationResult<EmployeeDto>> Handle(CreateEmployeeCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var error = await rules.ValidateAsync(null, email, request.DepartmentId, request.ManagerId, cancellationToken);

        if (error is not null) {
            return new OperationResult<EmployeeDto>(error.Status, Error : error.Error);
        }

        var employee = Employee.Hire(request.FirstName, request.LastName, email, request.HireDate, request.DepartmentId, request.ManagerId);

        context.Employees.Add(employee);
        await context.SaveChangesAsync(cancellationToken);

       
        var dto = await context.Employees
            .Where(e => e.Id == employee.Id)
            .Select(EmployeeMappings.ToDto)
            .FirstAsync(cancellationToken);

        return OperationResult<EmployeeDto>.Success(dto);
     
    }
}