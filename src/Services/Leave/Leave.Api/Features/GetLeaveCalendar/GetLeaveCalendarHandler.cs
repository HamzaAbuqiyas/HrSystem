using Leave.Api.Common;
using Leave.Api.Domain;
using Marten;

namespace Leave.Api.Features.GetLeaveCalendar;

// What the team calendar needs: who is away (no reasons: private), the holidays and the weekend days.
public record CalendarLeave(Guid Id, Guid EmployeeId, LeaveType Type, DateOnly StartDate, DateOnly EndDate, LeaveStatus Status, int Days);
public record CalendarHoliday(DateOnly Date, string Name);
public record LeaveCalendar(DateOnly From, DateOnly To, IReadOnlyList<DayOfWeek> WeekendDays, IReadOnlyList<CalendarHoliday> Holidays, IReadOnlyList<CalendarLeave> Leaves);

public class GetLeaveCalendarHandler(IQuerySession session, WorkCalendarService workCalendar)
{
    public async Task<LeaveCalendar> HandleAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        // A leave is visible if it OVERLAPS the range (starts before the end, ends after the start).
        var leaves = await session.Query<LeaveRequest>()
            .Where(l => (l.Status == LeaveStatus.Pending || l.Status == LeaveStatus.Approved)
                        && l.StartDate <= to && l.EndDate >= from)
            .OrderBy(l => l.StartDate)
            .ToListAsync(cancellationToken);

        var holidays = new List<CalendarHoliday>();
        IReadOnlyList<DayOfWeek> weekend = [];
        for (var year = from.Year; year <= to.Year; year++)
        {
            var calendar = await workCalendar.GetYearAsync(year, cancellationToken);
            weekend = calendar.WeekendDays.OrderBy(d => d).ToList();
            holidays.AddRange(calendar.Holidays
                .Where(h => h.Key >= from && h.Key <= to)
                .Select(h => new CalendarHoliday(h.Key, h.Value)));
        }

        return new LeaveCalendar(from, to, weekend, holidays.OrderBy(h => h.Date).ToList(),
            leaves.Select(l => new CalendarLeave(l.Id, l.EmployeeId, l.Type, l.StartDate, l.EndDate, l.Status, l.Days)).ToList());
    }
}
