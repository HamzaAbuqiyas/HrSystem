namespace Expenses.Api.Models;

public enum ExpenseCategory { Travel, Meals, Equipment, Training, Other }

// Submitted -> Approved -> Paid (by payroll)   or   Submitted -> Rejected
public enum ExpenseStatus { Submitted, Approved, Rejected, Paid }

public class ExpenseClaim
{
    public const decimal MaxAmount = 10_000m;

    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeEmail { get; set; } = string.Empty;
    public ExpenseCategory Category { get; set; }
    public decimal Amount { get; set; }
    public DateOnly ExpenseDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public ExpenseStatus Status { get; set; } = ExpenseStatus.Submitted;
    public string? DecidedBy { get; set; }
    public DateTime? DecidedAtUtc { get; set; }
    public string? RejectionReason { get; set; }
    public Guid? PaidInPayrollRunId { get; set; }
    public DateTime? PaidAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
