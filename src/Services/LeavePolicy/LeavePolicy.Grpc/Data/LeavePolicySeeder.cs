using BuildingBlocks.Seeding;
using LeavePolicy.Grpc.Models;
using Microsoft.EntityFrameworkCore;

namespace LeavePolicy.Grpc.Data;

// Fills EMPTY tables from seed/reference/*.json. Runs on every start; does nothing once data exists.
public static class LeavePolicySeeder
{
    private record LeaveTypeRow(string Name, int DaysPerYear, bool IsPaid);
    private record HolidayRow(DateOnly Date, string Name);

    public static async Task SeedAsync(LeavePolicyContext db, SeedFiles seed, CancellationToken ct = default)
    {
        if (!await db.Entitlements.AnyAsync(ct))
            db.Entitlements.AddRange((await seed.ReferenceAsync<LeaveTypeRow>("leave-types.json", ct))
                .Select((t, i) => new Entitlement { LeaveType = t.Name, DaysPerYear = t.DaysPerYear, IsPaid = t.IsPaid, SortOrder = i + 1 }));

        if (!await db.WeekendDays.AnyAsync(ct))
            db.WeekendDays.AddRange((await seed.ReferenceAsync<DayOfWeek>("weekend-days.json", ct)).Select(d => new WeekendDay { Day = d }));

        if (!await db.PublicHolidays.AnyAsync(ct))
            db.PublicHolidays.AddRange((await seed.ReferenceAsync<HolidayRow>("public-holidays.json", ct)).Select(h => new PublicHoliday { Date = h.Date, Name = h.Name }));

        await db.SaveChangesAsync(ct);
    }
}
