using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Identity.Api.Data;
using Identity.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.IntegrationTests;

// The demo logins (seed/demo/logins.json) for the README's "Try it in 2 minutes".
public class DemoLoginsTests(DemoIdentityApiFactory factory) : IClassFixture<DemoIdentityApiFactory>
{
    private sealed record Tokens(string AccessToken);
    private sealed record Me(string Email, string? EmployeeId, string[] Roles);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task DemoManager_CanLogIn_WithTheEmployeeIdFromTheDemoFiles()
    {
        var login = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email = "manager@hrsystem.local", password = "Demo#2026" }, Ct);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await login.Content.ReadFromJsonAsync<Tokens>(Ct))!.AccessToken);
        var me = await client.GetFromJsonAsync<Me>("/api/auth/me", Ct);

        Assert.Equal("e0000000-0000-0000-0000-000000000001", me!.EmployeeId);   // = Layla in seed/demo/employees.json
        Assert.Contains("Manager", me.Roles);
    }
}

// Its OWN class = its own fixture = its own database: this test DELETES the demo logins, and tests in one class share
// one database in an order xUnit doesn't promise. (Together with the test above, it failed in CI: wrong order.)
public class DemoLoginsOnARealSystemTests(DemoIdentityApiFactory factory) : IClassFixture<DemoIdentityApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task DemoLogins_AreNeverAddedToASystemThatAlreadyHasEmployeeLogins()
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // Pretend a real company: remove the demo logins, keep one real employee login.
        foreach (var demo in await users.Users.Where(u => u.Email!.EndsWith("@hrsystem.local") && u.EmployeeId != null).ToListAsync(Ct))
            await users.DeleteAsync(demo);
        await users.CreateAsync(new ApplicationUser { UserName = "real@company.local", Email = "real@company.local", EmployeeId = Guid.NewGuid() }, "Real#Person2026");

        // Next start-up (the seeder runs again)...
        await IdentitySeeder.SeedAsync(factory.Services, factory.Services.GetRequiredService<IConfiguration>());

        // ...must NOT bring back logins with a public password.
        Assert.Null(await users.FindByEmailAsync("manager@hrsystem.local"));
        Assert.Null(await users.FindByEmailAsync("employee@hrsystem.local"));
    }
}
