using Employees.Application.Common;
using MediatR;

namespace Employees.Application.Employees;

public record DeactivateEmployeeCommand(Guid Id) : IRequest<OperationResult>;
