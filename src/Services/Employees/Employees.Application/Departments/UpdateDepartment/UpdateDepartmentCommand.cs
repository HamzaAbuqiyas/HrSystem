using Employees.Application.Common;
using MediatR;

namespace Employees.Application.Departments;

public record UpdateDepartmentCommand(Guid Id, string Name) : IRequest<OperationResult>;