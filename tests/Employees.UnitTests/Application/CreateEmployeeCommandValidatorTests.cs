using Employees.Application.Employees;
using FluentValidation.TestHelper;

namespace Employees.UnitTests.Application;

public class CreateEmployeeCommandValidatorTests
{
    private readonly CreateEmployeeCommandValidator _validator = new();

    private static CreateEmployeeCommand ValidCommand() =>
        new("Lina", "Saleh", "lina@hrsystem.com", new DateOnly(2025, 1, 15), Guid.NewGuid(), null, "Developer", 1500m);

    [Fact]
    public void ValidCommand_HasNoErrors()
    {
        _validator.TestValidate(ValidCommand()).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void EmptyFirstName_HasError()
    {
        _validator.TestValidate(ValidCommand() with { FirstName = "" })
            .ShouldHaveValidationErrorFor(c => c.FirstName);
    }

    [Fact]
    public void BadEmail_HasError()
    {
        _validator.TestValidate(ValidCommand() with { Email = "not-an-email" })
            .ShouldHaveValidationErrorFor(c => c.Email);
    }

    [Fact]
    public void EmptyDepartment_HasError()
    {
        _validator.TestValidate(ValidCommand() with { DepartmentId = Guid.Empty })
            .ShouldHaveValidationErrorFor(c => c.DepartmentId);
    }
}
