namespace BuildingBlocks.Messaging.Events;

// Published by Payroll when a payslip is created (one per employee per payroll run).
public record PayslipIssuedIntegrationEvent(
    Guid PayslipId,
    Guid EmployeeId,
    int Year,
    int Month,
    decimal NetPay) : IntegrationEvent;
