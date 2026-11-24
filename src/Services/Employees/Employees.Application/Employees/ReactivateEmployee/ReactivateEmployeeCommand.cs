using Employees.Application.Common;
using MediatR;

namespace Employees.Application.Employees;

public record ReactivateEmployeeCommand(Guid Id) : IRequest<OperationResult>;
