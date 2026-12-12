using BuildingBlocks.Data;
using BuildingBlocks.ReferenceData;
using BuildingBlocks.Seeding;
using Employees.Application.Data;
using Employees.Infrastructure.Data;
using Employees.Infrastructure.Data.Interceptors;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MassTransit;

namespace Employees.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
    this IServiceCollection services, IConfiguration configuration)
    {
        // Uploaded files: on the local disk (a Docker volume). Swap for Blob/S3 by registering another IFileStorage.
        services.AddSingleton<Employees.Application.Documents.IFileStorage, Employees.Infrastructure.Files.LocalFileStorage>();

        var connectionString = configuration.GetConnectionString("EmployeesDb");

        // Sends the domain events each time SaveChanges runs.
        services.AddScoped<ISaveChangesInterceptor, DispatchDomainEventsInterceptor>();

        services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
        {
            options.AddInterceptors(serviceProvider.GetServices<ISaveChangesInterceptor>());
            options.UseSqlServer(connectionString);
        });

        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ApplicationDbContext>());

        // Health check: "can we reach the database?" (shown at /health)
        services.AddSeedFiles(); // reads seed/reference/*.json (starting reference data)
        services.AddHealthChecks().AddDbContextCheck<ApplicationDbContext>();

        return services;
    }

    // Transactional OUTBOX: IPublishEndpoint.Publish(...) no longer sends to RabbitMQ directly.
    // It adds a row to OutboxMessage, saved by the SAME SaveChanges as the employee (all or nothing).
    // A background delivery service then sends the rows to RabbitMQ, and retries while RabbitMQ is down.
    public static void AddEmployeesOutbox(this IBusRegistrationConfigurator bus)
    {
        bus.AddEntityFrameworkOutbox<ApplicationDbContext>(outbox =>
        {
            outbox.UseSqlServer();
            outbox.UseBusOutbox();
            outbox.QueryDelay = TimeSpan.FromSeconds(1); // how often to look for messages to send
        });
    }

    // Creates/updates the tables by running the EF Core migrations.
    // Used in Docker, where the database starts EMPTY.
    public static async Task MigrateDatabaseAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await context.MigrateWithRetryAsync();
        // Empty lists <- seed/reference/employees.json (never overwrites what an admin changed).
        var seed = scope.ServiceProvider.GetRequiredService<SeedFiles>();
        await context.SeedReferenceDataAsync(seed, "employees.json");
        // Demo company <- seed/demo (only when Seed:Demo=true and there are no employees yet).
        await context.SeedDemoCompanyAsync(seed);
    }
}
