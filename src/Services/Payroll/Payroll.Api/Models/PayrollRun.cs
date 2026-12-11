namespace Payroll.Api.Models;

// One payroll run = the salaries of ONE month for every active employee. Only one run per month.
public class PayrollRun
{
    public Guid Id { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public int WorkingDays { get; set; }
    public List<Payslip> Payslips { get; set; } = [];
}
