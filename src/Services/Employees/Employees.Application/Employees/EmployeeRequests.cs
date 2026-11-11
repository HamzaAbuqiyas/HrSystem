using System.ComponentModel.DataAnnotations;

namespace Employees.Application.Employees;

public record CreateEmployeeRequest(
    [Required, MaxLength(100)] string FirstName,
    [Required, MaxLength(100)] string LastName,
    [Required, EmailAddress, MaxLength(200)] string Email,
    DateOnly HireDate,
    Guid DepartmentId,
    Guid? ManagerId);

public record UpdateEmployeeRequest(
    [Required, MaxLength(100)] string FirstName,
    [Required, MaxLength(100)] string LastName,
    [Required, EmailAddress, MaxLength(200)] string Email,
    DateOnly HireDate,
    Guid DepartmentId,
    Guid? ManagerId);
