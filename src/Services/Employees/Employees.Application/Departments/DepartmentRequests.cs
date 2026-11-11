using System.ComponentModel.DataAnnotations;

namespace Employees.Application.Departments;

// What the client sends in the body of POST / PUT: { "name": "HR" }
// [ApiController] checks these attributes and returns 400 automatically if they fail.
public record CreateDepartmentRequest([Required, MaxLength(100)] string Name);

public record UpdateDepartmentRequest([Required, MaxLength(100)] string Name);
