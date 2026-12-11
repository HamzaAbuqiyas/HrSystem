using BuildingBlocks.ReferenceData;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Payroll.Api.Models;

namespace Payroll.Api.Data;

public class PayrollContext(DbContextOptions<PayrollContext> options) : DbContext(options)
{
    public DbSet<PayrollRun> Runs => Set<PayrollRun>();
    public DbSet<Payslip> Payslips => Set<Payslip>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PayrollRun>(e =>
        {
            e.HasIndex(r => new { r.Year, r.Month }).IsUnique(); // never pay the same month twice
            e.Property(r => r.CreatedBy).HasMaxLength(256);
            e.HasMany(r => r.Payslips).WithOne().HasForeignKey(p => p.PayrollRunId);
        });

        modelBuilder.Entity<Payslip>(e =>
        {
            e.HasIndex(p => p.EmployeeId);
            e.Property(p => p.EmployeeName).HasMaxLength(201);
            e.Property(p => p.Email).HasMaxLength(256);
            e.Property(p => p.JobTitle).HasMaxLength(100);
            e.Property(p => p.DepartmentName).HasMaxLength(100);
            foreach (var money in new[] { nameof(Payslip.BaseSalary), nameof(Payslip.UnpaidDeduction), nameof(Payslip.GrossPay),
                         nameof(Payslip.SocialSecurity), nameof(Payslip.IncomeTax), nameof(Payslip.NetPay), nameof(Payslip.Reimbursements) })
                e.Property(money).HasPrecision(18, 2);
        });

        // Tables for the MassTransit transactional outbox (same idea as in Employees).
        modelBuilder.AddReferenceData(); // Settings: tax and social security rates
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();
    }
}
