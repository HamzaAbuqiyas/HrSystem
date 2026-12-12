using Employees.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Employees.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Employees.Infrastructure.Data.Configurations;

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        // EmployeeId is a box around a Guid. The database only knows Guids, so we open/close the box.
        var employeeIdConverter = new ValueConverter<EmployeeId, Guid>(id => id.Value, value => new EmployeeId(value));

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasConversion(employeeIdConverter);
        builder.Property(e => e.ManagerId).HasConversion(employeeIdConverter);
        builder.Ignore(e => e.DomainEvents); // announcements live in memory, not in the database
        builder.Property(e => e.FirstName).IsRequired().HasMaxLength(100);
        builder.Property(e => e.LastName).IsRequired().HasMaxLength(100);
        builder.Property(e => e.Email).IsRequired().HasMaxLength(200);
        builder.HasIndex(e => e.Email).IsUnique();
        builder.Property(e => e.JobTitle).IsRequired().HasMaxLength(100);
        builder.Property(e => e.PhoneNumber).HasMaxLength(30);
        // Search matches the START of these columns (LIKE 'text%'), which an index can answer without reading every row.
        // (LastName, FirstName) also serves the list's sort order.
        builder.HasIndex(e => new { e.LastName, e.FirstName });
        builder.HasIndex(e => e.FirstName);
        builder.HasIndex(e => e.JobTitle);
        builder.Property(e => e.MonthlySalary).HasPrecision(18, 2); // money: never float/double

        builder.HasOne(e => e.Department)
            .WithMany(d => d.Employees)
            .HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Manager)
            .WithMany(m => m.DirectReports)
            .HasForeignKey(e => e.ManagerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
