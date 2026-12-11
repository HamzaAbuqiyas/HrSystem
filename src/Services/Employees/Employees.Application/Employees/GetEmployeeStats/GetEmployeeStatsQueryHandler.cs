using Employees.Application.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Employees;

public class GetEmployeeStatsQueryHandler(IApplicationDbContext context) : IRequestHandler<GetEmployeeStatsQuery, EmployeeStats>
{
    public async Task<EmployeeStats> Handle(GetEmployeeStatsQuery request, CancellationToken cancellationToken)
    {
        // Small company: load the few columns we need, then group in memory (simple and clear).
        var people = await context.Employees
            .Select(e => new { e.IsActive, e.HireDate, e.MonthlySalary, Department = e.Department.Name })
            .ToListAsync(cancellationToken);
        var departmentCount = await context.Departments.CountAsync(cancellationToken);

        var active = people.Where(p => p.IsActive).ToList();

        var byDepartment = active
            .GroupBy(p => p.Department)
            .Select(g => new DepartmentStats(g.Key, g.Count(), g.Sum(p => p.MonthlySalary), Math.Round(g.Average(p => p.MonthlySalary), 2)))
            .OrderByDescending(d => d.Headcount).ThenBy(d => d.Department)
            .ToList();

        // The last 12 months, oldest first, including months with 0 hires (a chart needs every month).
        var firstMonth = new DateOnly(request.Today.Year, request.Today.Month, 1).AddMonths(-11);
        var hires = Enumerable.Range(0, 12)
            .Select(i => firstMonth.AddMonths(i))
            .Select(m => new HiresPerMonth(m.Year, m.Month, people.Count(p => p.HireDate.Year == m.Year && p.HireDate.Month == m.Month)))
            .ToList();

        var averageTenure = active.Count == 0 ? 0
            : Math.Round(active.Average(p => (request.Today.DayNumber - p.HireDate.DayNumber) / 365.25), 1);

        return new EmployeeStats(active.Count, people.Count - active.Count, departmentCount,
            active.Sum(p => p.MonthlySalary), averageTenure, byDepartment, hires);
    }
}
