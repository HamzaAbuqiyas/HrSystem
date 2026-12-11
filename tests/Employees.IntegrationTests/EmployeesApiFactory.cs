using MassTransit;
using MassTransit.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace Employees.IntegrationTests;

// Starts the REAL Employees API in memory, against a REAL SQL Server in a throwaway Docker container
// (Testcontainers). RabbitMQ is replaced by MassTransit's in-memory test harness.
public class EmployeesApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _sqlServer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    public ITestHarness Harness => Services.GetTestHarness();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var connectionString = new SqlConnectionStringBuilder(_sqlServer.GetConnectionString())
        {
            InitialCatalog = "EmployeesTests"
        }.ConnectionString;

        builder.UseSetting("ConnectionStrings:EmployeesDb", connectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("FileStorage:RootPath", Path.Combine(Path.GetTempPath(), "hrsystem-test-files", Guid.NewGuid().ToString("N")));
        builder.UseSetting("Jwt:Issuer", TestJwt.Issuer);
        builder.UseSetting("Jwt:Audience", TestJwt.Audience);
        builder.UseSetting("Jwt:Key", TestJwt.Key);

        builder.ConfigureTestServices(services => services.AddMassTransitTestHarness());
    }

    public async ValueTask InitializeAsync() => await _sqlServer.StartAsync();

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _sqlServer.DisposeAsync();
    }
}
