namespace BuildingBlocks.Messaging.Events;

// Published by Leave.
public record LeaveRequestedIntegrationEvent(
    Guid LeaveId,
    Guid EmployeeId,
    string LeaveType,
    DateOnly StartDate,
    DateOnly EndDate) : IntegrationEvent;

public record LeaveApprovedIntegrationEvent(
    Guid LeaveId,
    Guid EmployeeId,
    string LeaveType,
    DateOnly StartDate,
    DateOnly EndDate) : IntegrationEvent;

public record LeaveRejectedIntegrationEvent(
    Guid LeaveId,
    Guid EmployeeId,
    string LeaveType,
    DateOnly StartDate,
    DateOnly EndDate) : IntegrationEvent;
