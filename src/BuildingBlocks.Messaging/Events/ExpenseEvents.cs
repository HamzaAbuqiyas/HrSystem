namespace BuildingBlocks.Messaging.Events;

// Published by Expenses when a manager approves or rejects a claim (Notifications emails the employee).
public record ExpenseClaimDecidedIntegrationEvent(Guid ClaimId, Guid EmployeeId, bool Approved, decimal Amount, string Description,
    string? Reason) : IntegrationEvent;

// Published by Payroll after a run: these claims were paid in this run (Expenses marks them Paid).
public record ExpensesReimbursedIntegrationEvent(Guid PayrollRunId, int Year, int Month, IReadOnlyList<Guid> ClaimIds) : IntegrationEvent;
