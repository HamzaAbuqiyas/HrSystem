using BuildingBlocks.ReferenceData;
using Employees.Application.Data;
using Employees.Domain.Entities;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Employees.Infrastructure.Data;

public class ApplicationDbContext : DbContext, IApplicationDbContext
{

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        modelBuilder.AddReferenceData(); // Lookups + Settings tables (admin-managed reference data)

        // OUTBOX tables (MassTransit): messages are first SAVED here, in the same transaction as the employee,
        // then a background service sends them to RabbitMQ. No more "saved but never announced".
        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();
    }
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }
    public DbSet<Employee> Employees { get; set; } = null!;
    public DbSet<Department> Departments { get; set; } = null!;
    public DbSet<PerformanceReview> PerformanceReviews { get; set; } = null!;
    public DbSet<EmployeeDocument> EmployeeDocuments { get; set; } = null!;
    public DbSet<LookupItem> Lookups { get; set; } = null!;

        

}
