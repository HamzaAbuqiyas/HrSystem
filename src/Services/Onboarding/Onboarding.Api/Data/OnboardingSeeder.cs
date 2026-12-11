using BuildingBlocks.Seeding;
using Microsoft.EntityFrameworkCore;
using Onboarding.Api.Models;

namespace Onboarding.Api.Data;

// The starting checklist templates come from seed/reference/onboarding-templates.json (only into an EMPTY table).
// After that, HR edits the templates in the app.
public static class OnboardingSeeder
{
    private record TemplateRow(ChecklistKind Kind, TaskOwner Owner, int DueOffsetDays, string Title);

    public static async Task SeedAsync(OnboardingContext db, SeedFiles seed, CancellationToken ct = default)
    {
        if (await db.Templates.AnyAsync(ct)) return;

        db.Templates.AddRange((await seed.ReferenceAsync<TemplateRow>("onboarding-templates.json", ct)).Select((t, i) => new TemplateTask
        {
            Id = Guid.NewGuid(), Kind = t.Kind, Owner = t.Owner, DueOffsetDays = t.DueOffsetDays, Title = t.Title, SortOrder = i + 1
        }));
        await db.SaveChangesAsync(ct);
    }
}
