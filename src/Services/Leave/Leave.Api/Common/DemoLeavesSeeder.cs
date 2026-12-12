using BuildingBlocks.Seeding;
using Leave.Api.Domain;
using Marten;

namespace Leave.Api.Common;

// A few demo leaves <- seed/demo/leaves.json, for the demo company that Employees seeds (same fixed EmployeeIds),
// so the demo manager has requests waiting in the approvals inbox.
// Runs only when Seed:Demo is true AND there are no leaves yet.
// Dates are RELATIVE ("2 weeks from now") so the demo never looks old. They fall on Sunday..Thursday,
// the default work week (weekend Friday + Saturday), so the working days are simply the number of days.
public static class DemoLeavesSeeder
{
    private sealed record LeaveRow(Guid EmployeeId, string Type, string Reason, int WeeksFromNow, int WorkDays, LeaveStatus Status);

    public static async Task SeedDemoLeavesAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var seed = scope.ServiceProvider.GetRequiredService<SeedFiles>();
        if (!seed.DemoEnabled) return;

        var session = scope.ServiceProvider.GetRequiredService<IDocumentSession>();
        if (await session.Query<LeaveRequest>().AnyAsync(ct)) return;

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var daysToSunday = (7 - (int)today.DayOfWeek) % 7;
        var nextSunday = today.AddDays(daysToSunday == 0 ? 7 : daysToSunday);

        foreach (var row in await seed.DemoAsync<LeaveRow>("leaves.json", ct))
        {
            var workDays = Math.Clamp(row.WorkDays, 1, 5); // stays inside one Sunday..Thursday week
            var start = nextSunday.AddDays(7 * (row.WeeksFromNow - 1));
            session.Store(new LeaveRequest
            {
                Id = Guid.NewGuid(),
                EmployeeId = row.EmployeeId,
                Type = row.Type,
                Reason = row.Reason,
                StartDate = start,
                EndDate = start.AddDays(workDays - 1),
                Days = workDays,
                Status = row.Status
            });
        }
        await session.SaveChangesAsync(ct);
    }
}
