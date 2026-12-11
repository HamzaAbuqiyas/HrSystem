using Employees.Domain.Entities;
using Employees.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Employees.Infrastructure.Data.Configurations;

public class EmployeeDocumentConfiguration : IEntityTypeConfiguration<EmployeeDocument>
{
    public void Configure(EntityTypeBuilder<EmployeeDocument> builder)
    {
        builder.HasKey(d => d.Id);
        builder.Property(d => d.EmployeeId).HasConversion(new ValueConverter<EmployeeId, Guid>(id => id.Value, v => new EmployeeId(v)));
        builder.HasOne<Employee>().WithMany().HasForeignKey(d => d.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(d => d.EmployeeId);
        builder.Property(d => d.Category).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.FileName).HasMaxLength(150).IsRequired();
        builder.Property(d => d.ContentType).HasMaxLength(50).IsRequired();
        builder.Property(d => d.StorageKey).HasMaxLength(100).IsRequired();
        builder.Property(d => d.UploadedBy).HasMaxLength(256).IsRequired();
    }
}
