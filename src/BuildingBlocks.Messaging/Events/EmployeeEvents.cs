namespace BuildingBlocks.Messaging.Events;

// Published by Employees. Only plain types (Guid, string): other services don't know Employees' classes.
public record EmployeeCreatedIntegrationEvent(
    Guid EmployeeId,
    string FirstName,
    string LastName,
    string Email,
    Guid DepartmentId) : IntegrationEvent;

// FullName was added later: optional, so old messages (without it) still deserialize.
public record EmployeeDeactivatedIntegrationEvent(Guid EmployeeId, string? FullName = null) : IntegrationEvent;

// Published by Employees when a manager submits a performance review (Notifications emails the employee).
public record PerformanceReviewSubmittedIntegrationEvent(
    Guid ReviewId,
    Guid EmployeeId,
    int Year,
    int Quarter,
    string ReviewerName) : IntegrationEvent;

// Published by Recruitment when someone applies on the careers page (Notifications sends a confirmation email).
public record CandidateAppliedIntegrationEvent(Guid CandidateId, string FullName, string Email, string JobTitle) : IntegrationEvent;
