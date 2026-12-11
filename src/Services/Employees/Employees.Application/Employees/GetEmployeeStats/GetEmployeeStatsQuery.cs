using MediatR;

namespace Employees.Application.Employees;

// Numbers for the admin reports page.
public record GetEmployeeStatsQuery(DateOnly Today) : IRequest<EmployeeStats>;

public record DepartmentStats(string Department, int Headcount, decimal MonthlyPayroll, decimal AverageSalary);
public record HiresPerMonth(int Year, int Month, int Hires);

public record EmployeeStats(
    int ActiveEmployees,
    int InactiveEmployees,
    int Departments,
    decimal MonthlyPayroll,
    double AverageTenureYears,
    IReadOnlyList<DepartmentStats> ByDepartment,
    IReadOnlyList<HiresPerMonth> HiresLast12Months);
