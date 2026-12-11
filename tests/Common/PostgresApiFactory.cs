using System.Net.Http.Headers;
using BuildingBlocks.Http;
using MassTransit;
using MassTransit.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;

namespace HrSystem.Tests.Common;

// The REAL service in memory + a REAL PostgreSQL container, migrated and seeded from seed/reference like in Docker.
// RabbitMQ -> MassTransit's in-memory test harness (consumers still run). Employees API -> FakeEmployeeDirectory.
public class PostgresApiFactory<TProgram>(string connectionStringName) : WebApplicationFactory<TProgram>, IAsyncLifetime where TProgram : class
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18").Build();

    public ITestHarness Harness => Services.GetTestHarness();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting($"ConnectionStrings:{connectionStringName}", _postgres.GetConnectionString());
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Jwt:Issuer", TestJwt.Issuer);
        builder.UseSetting("Jwt:Audience", TestJwt.Audience);
        builder.UseSetting("Jwt:Key", TestJwt.Key);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmployeeDirectory>();
            services.AddSingleton<IEmployeeDirectory, FakeEmployeeDirectory>();
            // The EF outbox sends published events about every second: wait a bit longer than the 1 s default.
            services.AddMassTransitTestHarness(x => x.SetTestTimeouts(testInactivityTimeout: TimeSpan.FromSeconds(10)));
        });
    }

    public HttpClient ClientAs(string role, Guid? employeeId = null)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestJwt.Create(role, employeeId));
        return client;
    }

    public async ValueTask InitializeAsync() => await _postgres.StartAsync();

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}
