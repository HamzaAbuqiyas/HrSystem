using Refit;

namespace Notifications.Worker.Clients;

// Refit: we only write the INTERFACE. Refit generates the HttpClient code that calls the Employees REST API.
public interface IEmployeesApi
{
    [Get("/api/employees/{id}")]
    Task<EmployeeContact> GetEmployeeAsync(Guid id, CancellationToken cancellationToken = default);
}

// Only the fields we need from Employees' EmployeeDto (the extra JSON fields are ignored).
public record EmployeeContact(Guid Id, string FirstName, string LastName, string Email, Guid? ManagerId)
{
    public string FullName => $"{FirstName} {LastName}";
}
