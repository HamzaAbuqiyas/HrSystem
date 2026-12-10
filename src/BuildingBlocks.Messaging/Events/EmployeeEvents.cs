namespace BuildingBlocks.Messaging.Events;

// Published by Employees. Only plain types (Guid, string): other services don't know Employees' classes.
public record EmployeeCreatedIntegrationEvent(
    Guid EmployeeId,
    string FirstName,
    string LastName,
    string Email,
    Guid DepartmentId) : IntegrationEvent;

public record EmployeeDeactivatedIntegrationEvent(Guid EmployeeId) : IntegrationEvent;
