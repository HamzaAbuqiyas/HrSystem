using Employees.Application.Common;
using MediatR;

namespace Employees.Application.Employees;

public record UpdateEmployeeCommand(Guid Id, string FirstName, string LastName, string Email, DateOnly HireDate, Guid DepartmentId, Guid? ManagerId) : IRequest<OperationResult>;