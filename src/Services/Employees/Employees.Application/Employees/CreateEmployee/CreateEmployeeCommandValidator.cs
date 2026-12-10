using FluentValidation;

namespace Employees.Application.Employees;

// Shape rules only. Rules that need the database (email unique, department exists...) stay in EmployeeRules.
public class CreateEmployeeCommandValidator : AbstractValidator<CreateEmployeeCommand>
{
    public CreateEmployeeCommandValidator()
    {
        RuleFor(c => c.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(c => c.LastName).NotEmpty().MaximumLength(100);
        RuleFor(c => c.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(c => c.HireDate).NotEmpty();
        RuleFor(c => c.DepartmentId).NotEmpty();
        RuleFor(c => c.JobTitle).NotEmpty().MaximumLength(100);
        RuleFor(c => c.MonthlySalary).InclusiveBetween(0, 1_000_000);
        RuleFor(c => c.PhoneNumber).MaximumLength(30);
    }
}
