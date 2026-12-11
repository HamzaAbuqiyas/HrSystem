using MediatR;

namespace Employees.Application.Employees;

// Names for a given set of people (e.g. everyone on leave this month in the team calendar), max 500 ids per call.
public record LookupEmployeesQuery(IReadOnlyCollection<Guid> Ids) : IRequest<List<EmployeeNameDto>>;

public record EmployeeNameDto(Guid Id, string FirstName, string LastName, string JobTitle, Guid DepartmentId, string DepartmentName);
