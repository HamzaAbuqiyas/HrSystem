namespace BuildingBlocks.Messaging.Events;

// Published by Employees. Only plain types (Guid, string): other services don't know Employees' classes.
public record EmployeeCreatedIntegrationEvent(
    Guid EmployeeId,
    string FirstName,
    string LastName,
    string Email,
    Guid DepartmentId) : IntegrationEvent;

public record EmployeeDeactivatedIntegrationEvent(Guid EmployeeId) : IntegrationEvent;

// Published by Employees when a manager submits a performance review (Notifications emails the employee).
public record PerformanceReviewSubmittedIntegrationEvent(
    Guid ReviewId,
    Guid EmployeeId,
    int Year,
    int Quarter,
    string ReviewerName) : IntegrationEvent;
