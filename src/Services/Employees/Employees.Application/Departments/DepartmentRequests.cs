namespace Employees.Application.Departments;

// What the client sends in the body of POST / PUT: { "name": "HR" }
// The rules live in the command validators (FluentValidation), not here.
public record CreateDepartmentRequest(string Name);

public record UpdateDepartmentRequest(string Name);
