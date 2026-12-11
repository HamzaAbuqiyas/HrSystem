namespace Payroll.Api.Calculation;

// The rates change by law, so they are DATA: the Settings table (admin edits them), read at the start of each payroll run.
public class PayrollOptions
{
    public decimal SocialSecurityRate { get; set; } // e.g. 0.075 = 7.5% of gross
    public decimal IncomeTaxRate { get; set; }      // e.g. 0.10 = 10% of (gross - social security)
}

public record PayslipAmounts(decimal UnpaidDeduction, decimal GrossPay, decimal SocialSecurity, decimal IncomeTax, decimal NetPay);

// PURE logic: numbers in, numbers out. No database, no HTTP: easy to unit test.
public static class PayslipCalculator
{
    public static PayslipAmounts Calculate(decimal baseSalary, int workingDays, int unpaidDays, PayrollOptions rates)
    {
        // Unpaid leave: lose one "day of salary" per unpaid working day (never more than the salary).
        var dailyRate = workingDays > 0 ? baseSalary / workingDays : 0m;
        var unpaidDeduction = Math.Min(baseSalary, Round(dailyRate * unpaidDays));

        var gross = baseSalary - unpaidDeduction;
        var socialSecurity = Round(gross * rates.SocialSecurityRate);
        var incomeTax = Round((gross - socialSecurity) * rates.IncomeTaxRate);
        var net = gross - socialSecurity - incomeTax;

        return new PayslipAmounts(unpaidDeduction, gross, socialSecurity, incomeTax, net);
    }

    // Money: 2 decimals, and .5 goes up (1.005 -> 1.01), like on a bank statement.
    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
