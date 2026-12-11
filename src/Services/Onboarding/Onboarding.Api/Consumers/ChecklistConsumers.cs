using BuildingBlocks.Messaging.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Onboarding.Api.Data;
using Onboarding.Api.Models;

namespace Onboarding.Api.Consumers;

// Someone was hired -> their onboarding checklist appears. Nobody has to create it by hand.
public class EmployeeCreatedConsumer(OnboardingContext db) : IConsumer<EmployeeCreatedIntegrationEvent>
{
    public Task Consume(ConsumeContext<EmployeeCreatedIntegrationEvent> context)
    {
        var e = context.Message;
        return ChecklistFactory.CreateAsync(db, e.Id, e.EmployeeId, $"{e.FirstName} {e.LastName}", ChecklistKind.Onboarding, e.OccurredOnUtc, context.CancellationToken);
    }
}

// Someone left -> their offboarding checklist appears.
public class EmployeeDeactivatedConsumer(OnboardingContext db) : IConsumer<EmployeeDeactivatedIntegrationEvent>
{
    public Task Consume(ConsumeContext<EmployeeDeactivatedIntegrationEvent> context)
    {
        var e = context.Message;
        return ChecklistFactory.CreateAsync(db, e.Id, e.EmployeeId, e.FullName ?? "Former employee", ChecklistKind.Offboarding, e.OccurredOnUtc, context.CancellationToken);
    }
}

public static class ChecklistFactory
{
    public static async Task CreateAsync(OnboardingContext db, Guid eventId, Guid employeeId, string name, ChecklistKind kind, DateTime when, CancellationToken ct)
    {
        if (await db.Checklists.AnyAsync(c => c.SourceEventId == eventId, ct))
            return; // the same event delivered twice: the checklist already exists (idempotent)

        var start = DateOnly.FromDateTime(when);
        var templates = await db.Templates.Where(t => t.Kind == kind).OrderBy(t => t.SortOrder).ToListAsync(ct);
        var checklist = new Checklist
        {
            Id = Guid.NewGuid(), SourceEventId = eventId, EmployeeId = employeeId, EmployeeName = name, Kind = kind,
            StartDate = start, CreatedAtUtc = DateTime.UtcNow,
            Tasks = templates.Select(t => new ChecklistTask
            {
                Id = Guid.NewGuid(), Title = t.Title, Owner = t.Owner, DueDate = start.AddDays(t.DueOffsetDays), SortOrder = t.SortOrder
            }).ToList()
        };
        db.Checklists.Add(checklist);
        await db.SaveChangesAsync(ct);
    }
}
