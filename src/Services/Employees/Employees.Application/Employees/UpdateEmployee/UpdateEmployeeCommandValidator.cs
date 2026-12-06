using FluentValidation;

namespace Employees.Application.Employees;

// Shape rules only. Rules that need the database (email unique, department exists...) stay in EmployeeRules.
public class UpdateEmployeeCommandValidator : AbstractValidator<UpdateEmployeeCommand>
{
    public UpdateEmployeeCommandValidator()
    {
        RuleFor(c => c.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(c => c.LastName).NotEmpty().MaximumLength(100);
        RuleFor(c => c.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(c => c.HireDate).NotEmpty();
        RuleFor(c => c.DepartmentId).NotEmpty();
    }
}
