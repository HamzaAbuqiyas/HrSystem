using Employees.Application.Common;
using MediatR;

namespace Employees.Application.Departments;

public record CreateDepartmentCommand(string Name) : IRequest<OperationResult<DepartmentDto>>;