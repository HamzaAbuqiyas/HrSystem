using Payroll.Api.Calculation;

namespace Payroll.UnitTests;

public class PayslipCalculatorTests
{
    private static readonly PayrollOptions Rates = new() { SocialSecurityRate = 0.075m, IncomeTaxRate = 0.10m };

    [Fact]
    public void NoUnpaidLeave_DeductsSocialSecurityThenTax()
    {
        var result = PayslipCalculator.Calculate(2000m, workingDays: 22, unpaidDays: 0, Rates);

        // 2000 gross -> 150 social security (7.5%) -> tax 10% of 1850 = 185 -> net 1665
        Assert.Equal(new PayslipAmounts(0m, 2000m, 150m, 185m, 1665m), result);
    }

    [Fact]
    public void UnpaidDays_RemoveADailyRatePerDay()
    {
        var result = PayslipCalculator.Calculate(2200m, workingDays: 22, unpaidDays: 2, Rates);

        Assert.Equal(200m, result.UnpaidDeduction); // 2200 / 22 = 100 per day
        Assert.Equal(2000m, result.GrossPay);
    }

    [Fact]
    public void Deduction_IsRoundedToCents()
    {
        var result = PayslipCalculator.Calculate(1000m, workingDays: 21, unpaidDays: 1, Rates);

        Assert.Equal(47.62m, result.UnpaidDeduction); // 47.619... -> 47.62
        Assert.Equal(952.38m, result.GrossPay);
    }

    [Fact]
    public void Deduction_NeverMoreThanTheSalary()
    {
        var result = PayslipCalculator.Calculate(1000m, workingDays: 20, unpaidDays: 25, Rates);

        Assert.Equal(1000m, result.UnpaidDeduction);
        Assert.Equal(0m, result.NetPay);
    }

    [Fact]
    public void NetPay_IsGrossMinusDeductions()
    {
        var r = PayslipCalculator.Calculate(3456.78m, workingDays: 23, unpaidDays: 3, Rates);

        Assert.Equal(r.GrossPay - r.SocialSecurity - r.IncomeTax, r.NetPay);
    }
}
