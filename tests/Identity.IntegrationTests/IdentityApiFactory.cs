using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace Identity.IntegrationTests;

// Starts the REAL Identity API in memory, against a REAL SQL Server in a throwaway Docker container (Testcontainers).
// No fake tokens here: Identity is the service that MAKES them, so the tests log in for real.
public class IdentityApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@test.local";
    public const string AdminPassword = "Admin#Test2026";

    private readonly MsSqlContainer _sqlServer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    // false = a clean install; DemoIdentityApiFactory turns the demo company on.
    protected virtual bool SeedDemo => false;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var connectionString = new SqlConnectionStringBuilder(_sqlServer.GetConnectionString()) { InitialCatalog = "IdentityTests" }.ConnectionString;

        builder.UseSetting("ConnectionStrings:IdentityDb", connectionString);
        builder.UseSetting("Jwt:Issuer", "test-issuer");
        builder.UseSetting("Jwt:Audience", "test-audience");
        builder.UseSetting("Jwt:Key", "integration-tests-signing-key-long-enough-0123456789");
        builder.UseSetting("Seed:AdminEmail", AdminEmail);
        builder.UseSetting("Seed:AdminPassword", AdminPassword);
        builder.UseSetting("Seed:NotificationsPassword", "");   // not needed here
        builder.UseSetting("Seed:Demo", SeedDemo.ToString());
        builder.UseSetting("Seed:Path", Path.Combine(RepoRoot(), "seed"));
        builder.UseSetting("Email:Provider", "Log");             // reset emails go to the log, not to a mail server
    }

    private static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "HrSystem.slnx"))) return dir.FullName;
        throw new InvalidOperationException("Repo root (HrSystem.slnx) not found");
    }

    public async ValueTask InitializeAsync() => await _sqlServer.StartAsync();

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _sqlServer.DisposeAsync();
    }
}

// Same API with Seed:Demo=true: the demo logins from seed/demo/logins.json are created at startup.
public class DemoIdentityApiFactory : IdentityApiFactory
{
    protected override bool SeedDemo => true;
}
