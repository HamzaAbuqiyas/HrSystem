namespace Expenses.Api.Models;

// Submitted -> Approved -> Paid (by payroll)   or   Submitted -> Rejected
public enum ExpenseStatus { Submitted, Approved, Rejected, Paid }

public class ExpenseClaim
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeEmail { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;   // a name from the "ExpenseCategory" list (admin-managed data)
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
