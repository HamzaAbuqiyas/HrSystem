using Employees.Domain.Exceptions;
using EmailAddress = Employees.Domain.ValueObjects.Email;

namespace Employees.Domain.Entities;

// A "rich" entity: everyone can READ, but only the entity's own methods can CHANGE it.
// Rules that need the database (email unique, manager exists...) stay in the handlers.
public class Employee
{
    public const int NameMaxLength = 100;

    public Guid Id { get; private set; }

    public string FirstName { get; private set; } = string.Empty;

    public string LastName { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public DateOnly HireDate { get; private set; }

    public bool IsActive { get; private set; } = true;

    public Guid DepartmentId { get; private set; }

    public Department Department { get; private set; } = null!;

    public Guid? ManagerId { get; private set; }

    public Employee? Manager { get; private set; }

    public ICollection<Employee> DirectReports { get; private set; } = new List<Employee>();

    // For EF Core only. From outside, use Employee.Hire(...).
    private Employee() { }

    public static Employee Hire(string firstName, string lastName, string email, DateOnly hireDate, Guid departmentId, Guid? managerId)
    {
        var employee = new Employee { Id = Guid.NewGuid() };
        employee.UpdateDetails(firstName, lastName, email, hireDate, departmentId, managerId);
        return employee;
    }

    public void UpdateDetails(string firstName, string lastName, string email, DateOnly hireDate, Guid departmentId, Guid? managerId)
    {
        if (managerId == Id)
            throw new DomainException("An employee cannot be their own manager.");

        FirstName = CleanName(firstName, "First name");
        LastName = CleanName(lastName, "Last name");
        Email = EmailAddress.Create(email).Value; // the Email box checks + cleans it
        HireDate = hireDate;
        DepartmentId = departmentId;
        ManagerId = managerId;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    public void Reactivate()
    {
        IsActive = true;
    }

    private static string CleanName(string name, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException($"{fieldName} is required.");

        var cleaned = name.Trim();

        if (cleaned.Length > NameMaxLength)
            throw new DomainException($"{fieldName} must be {NameMaxLength} characters or fewer.");

        return cleaned;
    }
}
