using MediatR;

namespace Employees.Application.Employees;


public record GetEmployeesQuery(bool IncludeInactive) : IRequest<List<EmployeeDto>>;
