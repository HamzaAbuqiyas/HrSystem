using Employees.Domain.Entities;
using Employees.Domain.Events;
using Employees.Domain.Exceptions;

namespace Employees.UnitTests.Domain;

public class EmployeeTests
{
    private static Employee NewEmployee() =>
        Employee.Hire("Lina", "Saleh", "lina@hrsystem.com", new DateOnly(2025, 1, 15), Guid.NewGuid(), managerId: null, "Developer", 1000m);

    [Fact]
    public void Hire_CreatesActiveEmployee_AndRaisesEmployeeHired()
    {
        var employee = NewEmployee();

        Assert.True(employee.IsActive);
        var hired = Assert.IsType<EmployeeHired>(Assert.Single(employee.DomainEvents));
        Assert.Equal(employee.Id, hired.EmployeeId);
        Assert.Equal("Lina", hired.FirstName);
        Assert.Equal("lina@hrsystem.com", hired.Email);
    }

    [Fact]
    public void Hire_CleansNames()
    {
        var employee = Employee.Hire("  Lina ", " Saleh  ", "lina@hrsystem.com", new DateOnly(2025, 1, 15), Guid.NewGuid(), null, "Developer", 1000m);

        Assert.Equal("Lina", employee.FirstName);
        Assert.Equal("Saleh", employee.LastName);
    }

    [Fact]
    public void Hire_EmptyFirstName_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            Employee.Hire(" ", "Saleh", "lina@hrsystem.com", new DateOnly(2025, 1, 15), Guid.NewGuid(), null, "Developer", 1000m));
    }

    [Fact]
    public void UpdateDetails_OwnManager_ThrowsDomainException()
    {
        var employee = NewEmployee();

        Assert.Throws<DomainException>(() =>
            employee.UpdateDetails("Lina", "Saleh", "lina@hrsystem.com", new DateOnly(2025, 1, 15), employee.DepartmentId, employee.Id, "Developer", 1000m));
    }

    [Fact]
    public void Deactivate_Twice_RaisesOnlyOneEvent()
    {
        var employee = NewEmployee();
        employee.ClearDomainEvents();

        employee.Deactivate();
        employee.Deactivate();

        Assert.False(employee.IsActive);
        Assert.IsType<EmployeeDeactivated>(Assert.Single(employee.DomainEvents));
    }

    [Fact]
    public void Hire_NegativeSalary_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            Employee.Hire("Lina", "Saleh", "lina@hrsystem.com", new DateOnly(2025, 1, 15), Guid.NewGuid(), null, "Developer", -1m));
    }

    [Fact]
    public void Hire_YoungerThan16_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            Employee.Hire("Lina", "Saleh", "lina@hrsystem.com", new DateOnly(2025, 1, 15), Guid.NewGuid(), null, "Intern", 500m,
                dateOfBirth: new DateOnly(2010, 1, 1)));
    }

    [Fact]
    public void Hire_StoresProfile_AndRoundsSalary()
    {
        var employee = Employee.Hire("Lina", "Saleh", "lina@hrsystem.com", new DateOnly(2025, 1, 15), Guid.NewGuid(), null, " Developer ", 1234.567m,
            phoneNumber: " +962 7 9000 0000 ", dateOfBirth: new DateOnly(1995, 5, 20));

        Assert.Equal("Developer", employee.JobTitle);
        Assert.Equal(1234.57m, employee.MonthlySalary);
        Assert.Equal("+962 7 9000 0000", employee.PhoneNumber);
    }

    [Fact]
    public void Reactivate_MakesEmployeeActiveAgain()
    {
        var employee = NewEmployee();
        employee.Deactivate();

        employee.Reactivate();

        Assert.True(employee.IsActive);
    }
}
