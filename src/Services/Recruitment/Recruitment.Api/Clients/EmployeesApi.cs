using Refit;

namespace Recruitment.Api.Clients;

// Hiring = creating the employee in the Employees service (it owns employees; we never write its database).
public interface IEmployeesApi
{
    [Post("/api/employees")]
    Task<CreatedEmployee> CreateEmployeeAsync([Body] NewEmployee employee, CancellationToken cancellationToken = default);
}

public record NewEmployee(string FirstName, string LastName, string Email, DateOnly HireDate, Guid DepartmentId, Guid? ManagerId,
    string JobTitle, decimal MonthlySalary, string? PhoneNumber);
public record CreatedEmployee(Guid Id);

