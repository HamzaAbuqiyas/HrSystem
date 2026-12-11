using Employees.Domain.Common;
using Employees.Domain.ValueObjects;

namespace Employees.Domain.Events;

// 📣 "A manager submitted a performance review."
public record PerformanceReviewSubmitted(Guid ReviewId, EmployeeId EmployeeId, int Year, int Quarter, int Rating, string ReviewerName) : IDomainEvent;
