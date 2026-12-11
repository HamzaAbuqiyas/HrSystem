using LeavePolicy.Grpc;
using MassTransit;
using MassTransit.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;

namespace Leave.IntegrationTests;

// The REAL Leave API in memory + a REAL PostgreSQL container (Marten creates its tables).
// gRPC LeavePolicy -> a fake client. RabbitMQ -> MassTransit's in-memory test harness.
public class LeaveApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18")
        .Build();

    public ITestHarness Harness => Services.GetTestHarness();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:LeavePostgres", _postgres.GetConnectionString());
        builder.UseSetting("Jwt:Issuer", TestJwt.Issuer);
        builder.UseSetting("Jwt:Audience", TestJwt.Audience);
        builder.UseSetting("Jwt:Key", TestJwt.Key);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<LeavePolicyProtoService.LeavePolicyProtoServiceClient>();
            services.AddSingleton<LeavePolicyProtoService.LeavePolicyProtoServiceClient, FakeLeavePolicyClient>();
            services.RemoveAll<BuildingBlocks.Http.IEmployeeDirectory>();
            services.AddSingleton<BuildingBlocks.Http.IEmployeeDirectory, FakeEmployeeDirectory>(); // no Employees service in tests
            // Events now leave through the outbox publisher (every 2 s): wait longer than the 1 s default.
            services.AddMassTransitTestHarness(x => x.SetTestTimeouts(testInactivityTimeout: TimeSpan.FromSeconds(10)));
        });
    }

    public async ValueTask InitializeAsync() => await _postgres.StartAsync();

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}
