using MediatR;

namespace Employees.Application.Employees;

// One PAGE of the employee list + the total, with an optional search. The Employees page never loads 5,000 rows at once.
public record GetEmployeesPageQuery(string? Search, Guid? DepartmentId, bool IncludeInactive, int Page, int PageSize) : IRequest<PagedResult<EmployeeDto>>;

public record PagedResult<T>(List<T> Items, int Total, int Page, int PageSize);
