using Employees.Application.Common;
using MediatR;

namespace Employees.Application.Departments;

public record DeleteDepartmentCommand(Guid Id) : IRequest<OperationResult>;