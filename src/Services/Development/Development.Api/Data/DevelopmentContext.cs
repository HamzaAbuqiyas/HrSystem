using Development.Api.Models;
using MassTransit;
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
            e.Property(c => c.Category).HasConversion<string>().HasMaxLength(20);
            e.HasData(SeedCourses.All);
        });
        b.Entity<Enrollment>(e =>
        {
            e.HasIndex(x => new { x.EmployeeId, x.CourseId });
            e.Property(x => x.EmployeeName).HasMaxLength(201);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        });
        b.AddOutboxMessageEntity();
        b.AddOutboxStateEntity();
    }
}

public static class SeedCourses
{
    private static Course C(string id, string title, CourseCategory cat, string provider, decimal hours, bool mandatory, int? validity, string desc) =>
        new() { Id = Guid.Parse(id), Title = title, Category = cat, Provider = provider, DurationHours = hours, Mandatory = mandatory, ValidityMonths = validity, Description = desc };

    public static readonly Course[] All =
    [
        C("5c0e2a10-0000-4000-8000-000000000001", "Code of Conduct", CourseCategory.Compliance, "HR team", 1, true, 12, "Our values, respectful behaviour, conflicts of interest and how to report a concern."),
        C("5c0e2a10-0000-4000-8000-000000000002", "Information Security Awareness", CourseCategory.Compliance, "IT security", 1.5m, true, 12, "Phishing, passwords, MFA and handling personal data."),
        C("5c0e2a10-0000-4000-8000-000000000003", "Fire Safety & First Aid", CourseCategory.Safety, "Civil Defense", 3, true, 24, "Evacuation plan, extinguishers and basic first aid."),
        C("5c0e2a10-0000-4000-8000-000000000004", "Clean Code in C#", CourseCategory.Technical, "Internal academy", 8, false, null, "Naming, small functions, SOLID and refactoring with tests."),
        C("5c0e2a10-0000-4000-8000-000000000005", "Leading Effective 1:1s", CourseCategory.Leadership, "Internal academy", 2, false, null, "Run one-to-ones that build trust and growth."),
        C("5c0e2a10-0000-4000-8000-000000000006", "Giving and Receiving Feedback", CourseCategory.SoftSkills, "Internal academy", 2, false, null, "The SBI model and how to make feedback useful."),
    ];
}
