namespace Employees.Application.Employees;

public record EmployeeDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    DateOnly HireDate,
    bool IsActive,
    Guid DepartmentId,
    string DepartmentName,
    Guid? ManagerId,
    string? ManagerName);
