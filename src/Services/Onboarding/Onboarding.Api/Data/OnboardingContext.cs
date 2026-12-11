using MassTransit;
using Microsoft.EntityFrameworkCore;
using Onboarding.Api.Models;

namespace Onboarding.Api.Data;

public class OnboardingContext(DbContextOptions<OnboardingContext> options) : DbContext(options)
{
    public DbSet<TemplateTask> Templates => Set<TemplateTask>();
    public DbSet<Checklist> Checklists => Set<Checklist>();
    public DbSet<ChecklistTask> Tasks => Set<ChecklistTask>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<TemplateTask>(e =>
        {
            e.Property(t => t.Title).HasMaxLength(200);
            e.Property(t => t.Kind).HasConversion<string>().HasMaxLength(20);
            e.Property(t => t.Owner).HasConversion<string>().HasMaxLength(20);
        });
        b.Entity<Checklist>(e =>
        {
            e.HasIndex(c => c.SourceEventId).IsUnique();
            e.HasIndex(c => c.EmployeeId);
            e.Property(c => c.EmployeeName).HasMaxLength(201);
            e.Property(c => c.Kind).HasConversion<string>().HasMaxLength(20);
            e.Ignore(c => c.Progress);
            e.HasMany(c => c.Tasks).WithOne().HasForeignKey(t => t.ChecklistId);
        });
        b.Entity<ChecklistTask>(e =>
        {
            e.Property(t => t.Title).HasMaxLength(200);
            e.Property(t => t.DoneBy).HasMaxLength(256);
            e.Property(t => t.Owner).HasConversion<string>().HasMaxLength(20);
        });
        b.AddOutboxMessageEntity();
        b.AddOutboxStateEntity();
    }
}

