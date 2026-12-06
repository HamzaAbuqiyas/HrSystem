using Employees.Domain.Common;
using Employees.Domain.Exceptions;

namespace Employees.Domain.Entities;

// A "rich" entity and an aggregate root (the boss): everyone can READ, but only its own methods can CHANGE it.
public class Department : AggregateRoot
{
    public const int NameMaxLength = 100;

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public ICollection<Employee> Employees { get; private set; } = new List<Employee>();

    // For EF Core only. From outside, use Department.Create(...).
    private Department() { }

    public static Department Create(string name)
    {
        var department = new Department { Id = Guid.NewGuid() };
        department.Rename(name);
        return department;
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Department name is required.");

        var cleaned = name.Trim();

        if (cleaned.Length > NameMaxLength)
            throw new DomainException($"Department name must be {NameMaxLength} characters or fewer.");

        Name = cleaned;
    }
}
