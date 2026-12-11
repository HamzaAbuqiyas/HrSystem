namespace Payroll.Api.Models;

// A SNAPSHOT: the name, job title and salary are copied at payroll time.
// If the salary changes next month, this old payslip must not change.
public class Payslip
{
    public Guid Id { get; set; }
    public Guid PayrollRunId { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Month { get; set; }

    public decimal BaseSalary { get; set; }
    public int WorkingDays { get; set; }
    public int UnpaidDays { get; set; }
    public decimal UnpaidDeduction { get; set; }
    public decimal GrossPay { get; set; }
    public decimal SocialSecurity { get; set; }
    public decimal IncomeTax { get; set; }
    public decimal Reimbursements { get; set; }   // approved expense claims, paid back (no tax on them)
    public decimal NetPay { get; set; }
}
