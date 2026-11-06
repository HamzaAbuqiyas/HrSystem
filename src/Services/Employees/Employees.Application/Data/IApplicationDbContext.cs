using Employees.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Data;

public interface IApplicationDbContext
{
    DbSet<Employee> Employees { get; }

    DbSet<Department> Departments { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
