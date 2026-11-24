using MediatR;

namespace Employees.Application.Employees;

public record GetEmployeeByIdQuery(Guid Id) : IRequest<EmployeeDto?>;