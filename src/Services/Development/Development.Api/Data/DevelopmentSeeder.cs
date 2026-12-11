using BuildingBlocks.ReferenceData;
using BuildingBlocks.Seeding;
using Development.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Development.Api.Data;

// Starting data from seed/reference/development.json (categories + settings) and development-courses.json (the catalog).
// Only fills EMPTY tables: after the first start, admins manage courses in the app.
public static class DevelopmentSeeder
{
    private record CourseRow(string Title, string Category, string Provider, decimal DurationHours, bool Mandatory, int? ValidityMonths, string Description);

    public static async Task SeedAsync(DevelopmentContext db, SeedFiles seed, CancellationToken ct = default)
    {
        await db.SeedReferenceDataAsync(seed, "development.json", ct);

        if (!await db.Courses.AnyAsync(ct))
        {
            db.Courses.AddRange((await seed.ReferenceAsync<CourseRow>("development-courses.json", ct)).Select(c => new Course
            {
                Id = Guid.NewGuid(), Title = c.Title, Category = c.Category, Provider = c.Provider, DurationHours = c.DurationHours,
                Mandatory = c.Mandatory, ValidityMonths = c.ValidityMonths, Description = c.Description
            }));
            await db.SaveChangesAsync(ct);
        }
    }
}
