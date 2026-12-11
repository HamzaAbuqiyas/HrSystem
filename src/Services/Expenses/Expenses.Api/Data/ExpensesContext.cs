using Expenses.Api.Models;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Expenses.Api.Data;

public class ExpensesContext(DbContextOptions<ExpensesContext> options) : DbContext(options)
{
    public DbSet<ExpenseClaim> Claims => Set<ExpenseClaim>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<ExpenseClaim>(e =>
        {
            e.HasIndex(c => c.EmployeeId);
            e.HasIndex(c => c.Status);
            e.Property(c => c.Amount).HasPrecision(18, 2);
            e.Property(c => c.EmployeeEmail).HasMaxLength(256);
            e.Property(c => c.Description).HasMaxLength(500);
            e.Property(c => c.DecidedBy).HasMaxLength(256);
            e.Property(c => c.RejectionReason).HasMaxLength(500);
            e.Property(c => c.Category).HasConversion<string>().HasMaxLength(20);
            e.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);
        });
        b.AddOutboxMessageEntity();
        b.AddOutboxStateEntity();
    }
}
