namespace Employees.Domain.Entities;

public class Employee
{
    public Guid Id { get; set; }

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public DateOnly HireDate { get; set; }

    public bool IsActive { get; set; } = true;

    public Guid DepartmentId { get; set; }

    public Department Department { get; set; } = null!;

    public Guid? ManagerId { get; set; }

    public Employee? Manager { get; set; }

    public ICollection<Employee> DirectReports { get; set; } = new List<Employee>();
}
