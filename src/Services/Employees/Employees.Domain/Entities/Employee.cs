using Employees.Domain.Common;
using Employees.Domain.Events;
using Employees.Domain.Exceptions;
using Employees.Domain.ValueObjects;
using EmailAddress = Employees.Domain.ValueObjects.Email;

namespace Employees.Domain.Entities;

// A "rich" entity and an aggregate root (the boss):
// everyone can READ, but only the entity's own methods can CHANGE it, and it announces what happened.
// Rules that need the database (email unique, manager exists...) stay in the handlers.
public class Employee : AggregateRoot
{
    public const int NameMaxLength = 100;

    public EmployeeId Id { get; private set; }

    public string FirstName { get; private set; } = string.Empty;

    public string LastName { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public DateOnly HireDate { get; private set; }

    public bool IsActive { get; private set; } = true;

    public Guid DepartmentId { get; private set; }

    public Department Department { get; private set; } = null!;

    public EmployeeId? ManagerId { get; private set; }

    public Employee? Manager { get; private set; }

    public ICollection<Employee> DirectReports { get; private set; } = new List<Employee>();

    // Profile
    public string JobTitle { get; private set; } = string.Empty;

    public string? PhoneNumber { get; private set; }

    public DateOnly? DateOfBirth { get; private set; }

    // Gross salary per month. Only Admin, the Payroll service and the employee themself can see it.
    public decimal MonthlySalary { get; private set; }

    // For EF Core only. From outside, use Employee.Hire(...).
    private Employee() { }

    public const int JobTitleMaxLength = 100;
    public const decimal MaxMonthlySalary = 1_000_000m;
    public const int MinimumAge = 16;

    public static Employee Hire(string firstName, string lastName, string email, DateOnly hireDate, Guid departmentId, EmployeeId? managerId,
        string jobTitle, decimal monthlySalary, string? phoneNumber = null, DateOnly? dateOfBirth = null)
    {
        var employee = new Employee { Id = EmployeeId.New() };
        employee.UpdateDetails(firstName, lastName, email, hireDate, departmentId, managerId, jobTitle, monthlySalary, phoneNumber, dateOfBirth);

        employee.AddDomainEvent(new EmployeeHired(employee.Id, employee.FirstName, employee.LastName, employee.Email, employee.DepartmentId)); // 📣
        return employee;
    }

    public void UpdateDetails(string firstName, string lastName, string email, DateOnly hireDate, Guid departmentId, EmployeeId? managerId,
        string jobTitle, decimal monthlySalary, string? phoneNumber = null, DateOnly? dateOfBirth = null)
    {
        if (managerId == Id)
            throw new DomainException("An employee cannot be their own manager.");

        FirstName = CleanName(firstName, "First name");
        LastName = CleanName(lastName, "Last name");
        Email = EmailAddress.Create(email).Value; // the Email box checks + cleans it
        HireDate = hireDate;
        DepartmentId = departmentId;
        ManagerId = managerId;

        JobTitle = CleanName(jobTitle, "Job title");

        if (monthlySalary < 0 || monthlySalary > MaxMonthlySalary)
            throw new DomainException($"Monthly salary must be between 0 and {MaxMonthlySalary:N0}.");
        MonthlySalary = decimal.Round(monthlySalary, 2);

        PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();
        if (PhoneNumber is { Length: > 30 })
            throw new DomainException("Phone number must be 30 characters or fewer.");

        // Business rule: nobody is hired before their 16th birthday.
        if (dateOfBirth is not null && dateOfBirth.Value.AddYears(MinimumAge) > hireDate)
            throw new DomainException($"An employee must be at least {MinimumAge} years old on the hire date.");
        DateOfBirth = dateOfBirth;
    }

    public void Deactivate()
    {
        if (!IsActive)
            return; // already inactive: nothing happened, so nothing to announce

        IsActive = false;
        AddDomainEvent(new EmployeeDeactivated(Id, $"{FirstName} {LastName}")); // 📣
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
