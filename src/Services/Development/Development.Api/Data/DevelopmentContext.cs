using Development.Api.Models;
using MassTransit;
using BuildingBlocks.ReferenceData;
using Microsoft.EntityFrameworkCore;

namespace Development.Api.Data;

public class DevelopmentContext(DbContextOptions<DevelopmentContext> options) : DbContext(options)
{
    public DbSet<Goal> Goals => Set<Goal>();
    public DbSet<KeyResult> KeyResults => Set<KeyResult>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Goal>(e =>
        {
            e.HasIndex(g => new { g.EmployeeId, g.Year, g.Quarter });
            e.Property(g => g.Title).HasMaxLength(200);
            e.Property(g => g.Description).HasMaxLength(2000);
            e.Property(g => g.CreatedBy).HasMaxLength(256);
            e.Ignore(g => g.Progress);
            e.HasMany(g => g.KeyResults).WithOne().HasForeignKey(k => k.GoalId).OnDelete(DeleteBehavior.Cascade);
        });
        b.Entity<KeyResult>(e =>
        {
            e.Property(k => k.Title).HasMaxLength(200);
            e.Property(k => k.Unit).HasMaxLength(20);
            e.Property(k => k.Start).HasPrecision(18, 2);
            e.Property(k => k.Target).HasPrecision(18, 2);
            e.Property(k => k.Current).HasPrecision(18, 2);
            e.Ignore(k => k.Progress);
        });
        b.Entity<Course>(e =>
        {
            e.Property(c => c.Title).HasMaxLength(200);
            e.Property(c => c.Description).HasMaxLength(2000);
            e.Property(c => c.Provider).HasMaxLength(100);
            e.Property(c => c.DurationHours).HasPrecision(6, 1);
            e.Property(c => c.Category).HasMaxLength(50);
        });
        b.Entity<Enrollment>(e =>
        {
            e.HasIndex(x => new { x.EmployeeId, x.CourseId });
            e.Property(x => x.EmployeeName).HasMaxLength(201);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        });
        b.AddReferenceData(); // Lookups (course categories) + Settings
        b.AddOutboxMessageEntity();
        b.AddOutboxStateEntity();
    }
}

