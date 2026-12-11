using Employees.Application.Employees;

namespace Employees.UnitTests;

// The "next birthday / anniversary" date math used by GET /api/employees/celebrations.
public class CelebrationDateTests
{
    [Theory]
    [InlineData("1990-12-20", "2026-12-11", "2026-12-20")] // later this year
    [InlineData("1990-12-11", "2026-12-11", "2026-12-11")] // today counts
    [InlineData("1990-01-05", "2026-12-11", "2027-01-05")] // already passed -> next year
    [InlineData("2000-02-29", "2026-02-01", "2026-02-28")] // born on 29 February, not a leap year -> 28 February
    [InlineData("2000-02-29", "2028-02-01", "2028-02-29")] // leap year -> the real day
    public void NextOccurrence_FindsTheNextTimeThatDayComesAround(string date, string today, string expected)
    {
        var next = GetCelebrationsQueryHandler.NextOccurrence(DateOnly.Parse(date), DateOnly.Parse(today));

        Assert.Equal(DateOnly.Parse(expected), next);
    }
}
