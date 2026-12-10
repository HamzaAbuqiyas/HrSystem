using Employees.Domain.Entities;
using Employees.Domain.Events;
using Employees.Domain.Exceptions;

namespace Employees.UnitTests.Domain;

public class EmployeeTests
{
    private static Employee NewEmployee() =>
        Employee.Hire("Lina", "Saleh", "lina@hrsystem.com", new DateOnly(2025, 1, 15), Guid.NewGuid(), managerId: null);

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
        var employee = Employee.Hire("  Lina ", " Saleh  ", "lina@hrsystem.com", new DateOnly(2025, 1, 15), Guid.NewGuid(), null);

        Assert.Equal("Lina", employee.FirstName);
        Assert.Equal("Saleh", employee.LastName);
    }

    [Fact]
    public void Hire_EmptyFirstName_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            Employee.Hire(" ", "Saleh", "lina@hrsystem.com", new DateOnly(2025, 1, 15), Guid.NewGuid(), null));
    }

    [Fact]
    public void UpdateDetails_OwnManager_ThrowsDomainException()
    {
        var employee = NewEmployee();

        Assert.Throws<DomainException>(() =>
            employee.UpdateDetails("Lina", "Saleh", "lina@hrsystem.com", new DateOnly(2025, 1, 15), employee.DepartmentId, employee.Id));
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
    public void Reactivate_MakesEmployeeActiveAgain()
    {
        var employee = NewEmployee();
        employee.Deactivate();

        employee.Reactivate();

        Assert.True(employee.IsActive);
    }
}
