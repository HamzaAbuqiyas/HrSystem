using BuildingBlocks.Seeding;
using Employees.Domain.Entities;
using Employees.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Employees.Infrastructure.Data;

// A small demo company <- seed/demo/departments.json + employees.json.
// Runs only when Seed:Demo is true AND there are no employees yet, so real data is never touched.
// The Ids are FIXED in the files: Identity's demo logins (seed/demo/logins.json) and Leave's demo leaves point to them.
public static class DemoCompanySeeder
{
    private sealed record DepartmentRow(Guid Id, string Name);

    private sealed record EmployeeRow(Guid Id, string FirstName, string LastName, string Email, DateOnly HireDate, Guid DepartmentId,
        Guid? ManagerId, string JobTitle, decimal MonthlySalary, string? PhoneNumber, DateOnly? DateOfBirth);

    public static async Task SeedDemoCompanyAsync(this ApplicationDbContext db, SeedFiles seed, CancellationToken ct = default)
    {
        if (!seed.DemoEnabled || await db.Employees.AnyAsync(ct))
            return;

        foreach (var row in await seed.DemoAsync<DepartmentRow>("departments.json", ct))
        {
            if (await db.Departments.AnyAsync(d => d.Id == row.Id, ct)) continue;

            var department = Department.Create(row.Name);           // the domain rules still check the name
            db.Entry(department).Property(d => d.Id).CurrentValue = row.Id; // ...but keep the Id from the file
            db.Departments.Add(department);
        }
        await db.SaveChangesAsync(ct);

        // One save per employee, in file order: a manager is listed (and saved) before the people who report to them.
        foreach (var row in await seed.DemoAsync<EmployeeRow>("employees.json", ct))
        {
            var employee = Employee.Hire(row.FirstName, row.LastName, row.Email, row.HireDate, row.DepartmentId,
                EmployeeId.From(row.ManagerId), row.JobTitle, row.MonthlySalary, row.PhoneNumber, row.DateOfBirth);
            db.Entry(employee).Property(e => e.Id).CurrentValue = new EmployeeId(row.Id);

            // Demo people were "already working here": no EmployeeHired event, so no welcome emails or onboarding tasks.
            employee.ClearDomainEvents();

            db.Employees.Add(employee);
            await db.SaveChangesAsync(ct);
        }
    }
}
