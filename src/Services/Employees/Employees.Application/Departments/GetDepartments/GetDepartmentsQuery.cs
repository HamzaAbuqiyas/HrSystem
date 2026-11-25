using MediatR;

namespace Employees.Application.Departments;

public record GetDepartmentsQuery : IRequest<List<DepartmentDto>>;