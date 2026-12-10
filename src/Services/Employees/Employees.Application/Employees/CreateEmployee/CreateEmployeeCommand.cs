using Employees.Application.Common;
using MediatR;

namespace Employees.Application.Employees;

public record CreateEmployeeCommand(string FirstName, string LastName, string Email, DateOnly HireDate, Guid DepartmentId, Guid? ManagerId,
    string JobTitle, decimal MonthlySalary, string? PhoneNumber = null, DateOnly? DateOfBirth = null) : IRequest<OperationResult<EmployeeDto>>;
