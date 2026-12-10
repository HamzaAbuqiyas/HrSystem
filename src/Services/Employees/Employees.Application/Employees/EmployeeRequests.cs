namespace Employees.Application.Employees;

// What the client sends in the body of POST / PUT.
// The rules live in the command validators (FluentValidation), not here.
public record CreateEmployeeRequest(
    string FirstName,
    string LastName,
    string Email,
    DateOnly HireDate,
    Guid DepartmentId,
    Guid? ManagerId,
    string JobTitle,
    decimal MonthlySalary,
    string? PhoneNumber = null,
    DateOnly? DateOfBirth = null);

public record UpdateEmployeeRequest(
    string FirstName,
    string LastName,
    string Email,
    DateOnly HireDate,
    Guid DepartmentId,
    Guid? ManagerId,
    string JobTitle,
    decimal MonthlySalary,
    string? PhoneNumber = null,
    DateOnly? DateOfBirth = null);
