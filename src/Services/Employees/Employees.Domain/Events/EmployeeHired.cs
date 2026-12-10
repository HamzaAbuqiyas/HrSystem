using Employees.Domain.Common;
using Employees.Domain.ValueObjects;

namespace Employees.Domain.Events;

// 📣 "A new employee was hired."
public record EmployeeHired(EmployeeId EmployeeId, string FirstName, string LastName, string Email, Guid DepartmentId) : IDomainEvent;
