using Employees.Domain.Entities;
using Employees.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Employees.Infrastructure.Data.Configurations;

public class PerformanceReviewConfiguration : IEntityTypeConfiguration<PerformanceReview>
{
    public void Configure(EntityTypeBuilder<PerformanceReview> builder)
    {
        var employeeIdConverter = new ValueConverter<EmployeeId, Guid>(id => id.Value, value => new EmployeeId(value));

        builder.HasKey(r => r.Id);
        builder.Ignore(r => r.DomainEvents);
        builder.Property(r => r.EmployeeId).HasConversion(employeeIdConverter);
        builder.Property(r => r.ReviewerId).HasConversion(employeeIdConverter);

        // The link to Employee by its Id (a foreign key), without a navigation property: separate aggregates.
        builder.HasOne<Employee>().WithMany().HasForeignKey(r => r.EmployeeId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.EmployeeId, r.Year, r.Quarter }).IsUnique(); // one review per quarter
        builder.Property(r => r.ReviewerName).HasMaxLength(201).IsRequired();
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20); // "Draft" in the table, not 0
        foreach (var text in new[] { nameof(PerformanceReview.Strengths), nameof(PerformanceReview.Improvements),
                     nameof(PerformanceReview.Goals), nameof(PerformanceReview.EmployeeComment) })
            builder.Property(text).HasMaxLength(PerformanceReview.TextMaxLength);
    }
}
