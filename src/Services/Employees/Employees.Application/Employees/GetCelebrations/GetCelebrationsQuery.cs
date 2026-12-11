using MediatR;

namespace Employees.Application.Employees;

// Birthdays and work anniversaries in the next <Days> days: the first <Take>, plus how many there are in total.
// (With 5,000 people that's ~400 a month: the dashboard shows the nearest ones, it never needs the whole company.)
public record GetCelebrationsQuery(DateOnly Today, int Days, int Take) : IRequest<CelebrationsDto>;

public record CelebrationDto(Guid EmployeeId, string FirstName, string LastName, string Kind, DateOnly Date, int? Years);
public record CelebrationsDto(List<CelebrationDto> Items, int Total);
