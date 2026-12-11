using BuildingBlocks.ReferenceData;
using Employees.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Employees.Application.Data;

public interface IApplicationDbContext
{
    DbSet<Employee> Employees { get; }

    DbSet<Department> Departments { get; }

    DbSet<PerformanceReview> PerformanceReviews { get; }

    DbSet<EmployeeDocument> EmployeeDocuments { get; }

    DbSet<LookupItem> Lookups { get; }   // admin-managed lists (document categories)

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
