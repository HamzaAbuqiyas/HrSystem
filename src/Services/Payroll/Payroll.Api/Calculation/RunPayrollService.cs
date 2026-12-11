using BuildingBlocks.Messaging.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Payroll.Api.Clients;
using Payroll.Api.Data;
using Payroll.Api.Models;

namespace Payroll.Api.Calculation;

public enum RunPayrollOutcome { Created, InvalidMonth, AlreadyExists }
public record RunPayrollResult(RunPayrollOutcome Outcome, PayrollRun? Run = null, string? Error = null);

// Runs the payroll of one month:
// 1. salaries from Employees (REST)   2. unpaid days from Leave (REST)   3. calculate   4. save + publish (outbox).
public class RunPayrollService(
    PayrollContext db,
    IEmployeesApi employeesApi,
    ILeaveApi leaveApi,
    IPublishEndpoint publishEndpoint,
    IOptions<PayrollOptions> options,
    TimeProvider clock,
    ILogger<RunPayrollService> logger)
{
    public async Task<RunPayrollResult> RunAsync(int year, int month, string createdBy, CancellationToken cancellationToken)
    {
        if (month is < 1 or > 12 || year < 2000)
            return new RunPayrollResult(RunPayrollOutcome.InvalidMonth, Error: "Invalid year or month.");

        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var first = new DateOnly(year, month, 1);
        if (first > today)
            return new RunPayrollResult(RunPayrollOutcome.InvalidMonth, Error: "You can't run the payroll of a future month.");

        if (await db.Runs.AnyAsync(r => r.Year == year && r.Month == month, cancellationToken))
            return new RunPayrollResult(RunPayrollOutcome.AlreadyExists, Error: $"The payroll of {year}-{month:00} was already run.");

        var last = first.AddMonths(1).AddDays(-1);
        var employees = await employeesApi.GetEmployeesAsync(cancellationToken);           // active employees only
        var leave = await leaveApi.GetPayrollSummaryAsync(year, month, cancellationToken);
        var unpaid = leave.Unpaid.ToDictionary(u => u.EmployeeId, u => u.Days);

        var run = new PayrollRun
        {
            Id = Guid.NewGuid(), Year = year, Month = month, WorkingDays = leave.WorkingDays,
            CreatedAtUtc = clock.GetUtcNow().UtcDateTime, CreatedBy = createdBy
        };

        // Who is paid: hired before the end of the month, with a salary.
        foreach (var e in employees.Where(e => e.HireDate <= last && e.MonthlySalary > 0).OrderBy(e => e.LastName))
        {
            var unpaidDays = unpaid.GetValueOrDefault(e.Id);
            var amounts = PayslipCalculator.Calculate(e.MonthlySalary!.Value, leave.WorkingDays, unpaidDays, options.Value);

            var payslip = new Payslip
            {
                Id = Guid.NewGuid(), PayrollRunId = run.Id, EmployeeId = e.Id, EmployeeName = $"{e.FirstName} {e.LastName}",
                Email = e.Email, JobTitle = e.JobTitle, DepartmentName = e.DepartmentName, Year = year, Month = month,
                BaseSalary = e.MonthlySalary.Value, WorkingDays = leave.WorkingDays, UnpaidDays = unpaidDays,
                UnpaidDeduction = amounts.UnpaidDeduction, GrossPay = amounts.GrossPay, SocialSecurity = amounts.SocialSecurity,
                IncomeTax = amounts.IncomeTax, NetPay = amounts.NetPay
            };
            run.Payslips.Add(payslip);

            // With the bus outbox this does NOT go to RabbitMQ yet: it's saved with the payslips below.
            await publishEndpoint.Publish(new PayslipIssuedIntegrationEvent(payslip.Id, e.Id, year, month, payslip.NetPay), cancellationToken);
        }

        db.Runs.Add(run);
        await db.SaveChangesAsync(cancellationToken); // run + payslips + outbox messages: all or nothing

        logger.LogInformation("Payroll {Year}-{Month} run by {User}: {Count} payslips", year, month, createdBy, run.Payslips.Count);
        return new RunPayrollResult(RunPayrollOutcome.Created, run);
    }
}
