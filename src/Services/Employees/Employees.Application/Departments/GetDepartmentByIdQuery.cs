using MediatR;

namespace Employees.Application.Departments;

public record GetDepartmentByIdQuery(Guid Id) : IRequest<DepartmentDto?>;