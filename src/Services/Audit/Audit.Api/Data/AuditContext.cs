using Audit.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Audit.Api.Data;

public class AuditContext(DbContextOptions<AuditContext> options) : DbContext(options)
{
    public DbSet<AuditEntry> Entries => Set<AuditEntry>();

    protected override void OnModelCreating(ModelBuilder b) => b.Entity<AuditEntry>(e =>
    {
        e.Property(a => a.Id).ValueGeneratedNever();
        e.HasIndex(a => a.OccurredOnUtc);
        e.HasIndex(a => new { a.EmployeeId, a.OccurredOnUtc });
        e.HasIndex(a => a.EventType);
        e.Property(a => a.EventType).HasMaxLength(100);
        e.Property(a => a.Source).HasMaxLength(50);
        e.Property(a => a.Summary).HasMaxLength(500);
        e.Property(a => a.EmployeeMessage).HasMaxLength(500);
        e.Property(a => a.PayloadJson).HasColumnType("jsonb"); // PostgreSQL JSON: can be queried later
    });
}
