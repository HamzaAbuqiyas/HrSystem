using System.Net.Http.Headers;
using System.Net.Http.Json;
using BuildingBlocks.Messaging.Events;
using Employees.Application.Employees;
using Microsoft.AspNetCore.Hosting;

namespace Employees.IntegrationTests;

// Same API with Seed:Demo=true: the demo company from seed/demo is loaded into the empty database at startup.
public class DemoEmployeesApiFactory : EmployeesApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Seed:Demo", "true");
        builder.UseSetting("Seed:Path", Path.Combine(RepoRoot(), "seed"));
    }

    private static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "HrSystem.slnx"))) return dir.FullName;
        throw new InvalidOperationException("Repo root (HrSystem.slnx) not found");
    }
}

public class DemoCompanyTests(DemoEmployeesApiFactory factory) : IClassFixture<DemoEmployeesApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly Guid Layla = Guid.Parse("e0000000-0000-0000-0000-000000000001"); // the demo manager

    private HttpClient Admin()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestJwt.Create("Admin"));
        return client;
    }

    [Fact]
    public async Task DemoCompany_IsLoaded_WithTheFixedIdsAndTheManagerHierarchy()
    {
        var manager = await Admin().GetFromJsonAsync<EmployeeDto>($"/api/employees/{Layla}", Ct);
        var team = await Admin().GetFromJsonAsync<List<EmployeeDto>>($"/api/employees?managerId={Layla}", Ct);

        Assert.Equal("manager@hrsystem.local", manager!.Email);   // the demo login's email (seed/demo/logins.json)
        Assert.Equal(3, team!.Count);
        Assert.All(team, e => Assert.Equal(Layla, e.ManagerId));
    }

    [Theory]
    [InlineData("Lay", 1)]          // start of a first name
    [InlineData("khou", 1)]         // start of a last name, any case
    [InlineData("Layla Had", 1)]    // first name + start of the last name
    [InlineData("Software", 2)]     // start of a job title
    [InlineData("employee@", 1)]    // start of an email
    [InlineData("ayla", 0)]         // the MIDDLE of a name: not a match any more (prefix search can use an index)
    public async Task Search_MatchesTheStartOfNamesEmailsAndJobTitles(string search, int expected)
    {
        var page = await Admin().GetFromJsonAsync<PagedResult<EmployeeDto>>($"/api/employees/page?search={Uri.EscapeDataString(search)}", Ct);
        Assert.Equal(expected, page!.Total);
    }

    [Fact]
    public async Task DemoPeople_DoNotTriggerEmployeeCreatedEvents()
    {
        // The demo people "already worked here": no welcome emails, no onboarding checklists.
        await Admin().GetAsync("/api/employees", Ct); // the API (and its seeding) has started
        Assert.False(factory.Harness.Published.Select<EmployeeCreatedIntegrationEvent>().Any());
    }
}
