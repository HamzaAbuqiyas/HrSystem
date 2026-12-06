using System.Linq.Expressions;
using Employees.Domain.Entities;

namespace Employees.Application.Employees;

// One mapping, shared by every handler (DRY - Don't Repeat Yourself).
// EF Core turns it into a single SQL SELECT with JOINs.
// (Phase 2 part 4: Mapster will do this mapping for us.)
public static class EmployeeMappings
{
    public static readonly Expression<Func<Employee, EmployeeDto>> ToDto = e =>
        new EmployeeDto(
            e.Id.Value,
            e.FirstName,
            e.LastName,
            e.Email,
            e.HireDate,
            e.IsActive,
            e.DepartmentId,
            e.Department.Name,
            e.ManagerId == null ? null : e.ManagerId.Value.Value,
            e.Manager == null ? null : e.Manager.FirstName + " " + e.Manager.LastName);
}
