using MediatR;

namespace Employees.Application.Employees;

// ManagerId: only that manager's DIRECT reports, filtered in SQL (used by the team checks and the manager pages).
public record GetEmployeesQuery(bool IncludeInactive, Guid? ManagerId = null) : IRequest<List<EmployeeDto>>;
