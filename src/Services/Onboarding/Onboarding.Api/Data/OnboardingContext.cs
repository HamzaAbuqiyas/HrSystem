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
            e.HasData(DefaultTemplates.All);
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

// The starting templates (seed data, fixed Ids so the migration is stable). HR can change them in the app.
public static class DefaultTemplates
{
    private static int _order;
    private static TemplateTask T(string id, ChecklistKind kind, TaskOwner owner, int offset, string title) =>
        new() { Id = Guid.Parse(id), Kind = kind, Owner = owner, DueOffsetDays = offset, Title = title, SortOrder = ++_order };

    public static readonly TemplateTask[] All =
    [
        T("0b6f1c3e-0001-4000-8000-000000000001", ChecklistKind.Onboarding, TaskOwner.HR, -3, "Send the signed employment contract"),
        T("0b6f1c3e-0001-4000-8000-000000000002", ChecklistKind.Onboarding, TaskOwner.IT, -2, "Create email and system accounts"),
        T("0b6f1c3e-0001-4000-8000-000000000003", ChecklistKind.Onboarding, TaskOwner.IT, -1, "Prepare and assign a laptop"),
        T("0b6f1c3e-0001-4000-8000-000000000004", ChecklistKind.Onboarding, TaskOwner.Manager, -1, "Plan the first-week schedule"),
        T("0b6f1c3e-0001-4000-8000-000000000005", ChecklistKind.Onboarding, TaskOwner.HR, 0, "Collect ID and bank details for payroll"),
        T("0b6f1c3e-0001-4000-8000-000000000006", ChecklistKind.Onboarding, TaskOwner.Manager, 0, "Introduce the team and assign a buddy"),
        T("0b6f1c3e-0001-4000-8000-000000000007", ChecklistKind.Onboarding, TaskOwner.Employee, 3, "Read the employee handbook"),
        T("0b6f1c3e-0001-4000-8000-000000000008", ChecklistKind.Onboarding, TaskOwner.Employee, 3, "Upload a copy of your ID in Documents"),
        T("0b6f1c3e-0001-4000-8000-000000000009", ChecklistKind.Onboarding, TaskOwner.Employee, 14, "Complete the mandatory trainings"),
        T("0b6f1c3e-0001-4000-8000-00000000000a", ChecklistKind.Onboarding, TaskOwner.Manager, 30, "30-day check-in meeting"),
        T("0b6f1c3e-0002-4000-8000-000000000001", ChecklistKind.Offboarding, TaskOwner.IT, 0, "Disable email and system accounts"),
        T("0b6f1c3e-0002-4000-8000-000000000002", ChecklistKind.Offboarding, TaskOwner.IT, 0, "Collect laptop, badge and equipment"),
        T("0b6f1c3e-0002-4000-8000-000000000003", ChecklistKind.Offboarding, TaskOwner.Manager, 0, "Knowledge handover to the team"),
        T("0b6f1c3e-0002-4000-8000-000000000004", ChecklistKind.Offboarding, TaskOwner.HR, 1, "Exit interview"),
        T("0b6f1c3e-0002-4000-8000-000000000005", ChecklistKind.Offboarding, TaskOwner.HR, 3, "Issue the experience letter"),
        T("0b6f1c3e-0002-4000-8000-000000000006", ChecklistKind.Offboarding, TaskOwner.HR, 5, "Final payroll settlement"),
    ];
}
