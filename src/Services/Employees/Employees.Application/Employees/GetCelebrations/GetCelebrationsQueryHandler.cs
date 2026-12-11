using Employees.Application.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Employees;

public class GetCelebrationsQueryHandler(IApplicationDbContext context) : IRequestHandler<GetCelebrationsQuery, CelebrationsDto>
{
    public async Task<CelebrationsDto> Handle(GetCelebrationsQuery request, CancellationToken cancellationToken)
    {
        // Only the 5 columns we need (not the whole DTO). The date math is easier in C#; the controller caches the result.
        var people = await context.Employees.AsNoTracking()
            .Where(e => e.IsActive)
            .Select(e => new { Id = e.Id.Value, e.FirstName, e.LastName, e.DateOfBirth, e.HireDate })
            .ToListAsync(cancellationToken);

        var until = request.Today.AddDays(request.Days);
        var all = new List<CelebrationDto>();
        foreach (var p in people)
        {
            if (p.DateOfBirth is { } birth && NextOccurrence(birth, request.Today) is var birthday && birthday <= until)
                all.Add(new CelebrationDto(p.Id, p.FirstName, p.LastName, "Birthday", birthday, null));

            var anniversary = NextOccurrence(p.HireDate, request.Today);
            var years = anniversary.Year - p.HireDate.Year;
            if (years >= 1 && anniversary <= until)
                all.Add(new CelebrationDto(p.Id, p.FirstName, p.LastName, "Anniversary", anniversary, years));
        }

        var items = all.OrderBy(c => c.Date).ThenBy(c => c.LastName).Take(request.Take).ToList();
        return new CelebrationsDto(items, all.Count);
    }

    // The next time this day/month comes around (today included). 29 February -> 28 February in other years.
    public static DateOnly NextOccurrence(DateOnly date, DateOnly today)
    {
        DateOnly In(int year) => new(year, date.Month, Math.Min(date.Day, DateTime.DaysInMonth(year, date.Month)));
        var thisYear = In(today.Year);
        return thisYear >= today ? thisYear : In(today.Year + 1);
    }
}
