using Employees.Domain.Common;
using Employees.Domain.ValueObjects;

namespace Employees.Domain.Events;

// 📣 "An employee was deactivated."
public record EmployeeDeactivated(EmployeeId EmployeeId, string FullName) : IDomainEvent;
