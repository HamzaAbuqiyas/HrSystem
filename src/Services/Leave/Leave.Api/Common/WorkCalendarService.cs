using System.Globalization;
using LeavePolicy.Grpc;
using Microsoft.Extensions.Caching.Memory;

namespace Leave.Api.Common;

// Knows which days are WORKING days: not a weekend day, not a public holiday.
// The rules live in LeavePolicy (gRPC); we keep them 10 minutes in memory (they rarely change).
public class WorkCalendarService(LeavePolicyProtoService.LeavePolicyProtoServiceClient leavePolicy, IMemoryCache cache)
{
    public record YearCalendar(int Year, HashSet<DayOfWeek> WeekendDays, Dictionary<DateOnly, string> Holidays);

    public async Task<YearCalendar> GetYearAsync(int year, CancellationToken cancellationToken)
    {
        return (await cache.GetOrCreateAsync(CacheKey(year), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10);
            var calendar = await leavePolicy.GetWorkCalendarAsync(new GetWorkCalendarRequest { Year = year }, cancellationToken: cancellationToken);

            return new YearCalendar(
                year,
                calendar.WeekendDays.Select(d => (DayOfWeek)d).ToHashSet(),
                calendar.Holidays.ToDictionary(h => DateOnly.ParseExact(h.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture), h => h.Name));
        }))!;
    }

    // 2027-07-01 (Thu) -> 2027-07-04 (Sun) with a Fri+Sat weekend = 2 working days.
    public async Task<int> CountWorkingDaysAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var count = 0;
        YearCalendar? calendar = null;

        for (var day = from; day <= to; day = day.AddDays(1))
        {
            if (calendar is null || calendar.Year != day.Year)
                calendar = await GetYearAsync(day.Year, cancellationToken);

            if (!calendar.WeekendDays.Contains(day.DayOfWeek) && !calendar.Holidays.ContainsKey(day))
                count++;
        }

        return count;
    }

    public void Forget(int year) => cache.Remove(CacheKey(year)); // after a holiday was added / removed
    public void ForgetAround(int year) { for (var y = year - 2; y <= year + 2; y++) Forget(y); } // after the work week changed

    private static string CacheKey(int year) => $"work-calendar:{year}";
}
