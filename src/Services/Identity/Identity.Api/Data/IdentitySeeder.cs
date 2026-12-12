using BuildingBlocks.Data;
using BuildingBlocks.Auth;
using BuildingBlocks.Seeding;
using Identity.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Identity.Api.Data;

// Runs at startup: creates the tables, the 4 roles and the first accounts.
// Passwords come from configuration (.env / User Secrets), never from the code.
public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;

        await provider.GetRequiredService<IdentityContext>().MigrateWithRetryAsync();

        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { Roles.Admin, Roles.Manager, Roles.Employee, Roles.Service })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        await CreateUserAsync(userManager, configuration["Seed:AdminEmail"], configuration["Seed:AdminPassword"], Roles.Admin);
        await CreateUserAsync(userManager, configuration["Seed:NotificationsEmail"], configuration["Seed:NotificationsPassword"], Roles.Service);

        await SeedDemoLoginsAsync(userManager, provider.GetRequiredService<SeedFiles>());
    }

    private sealed record DemoLogin(string Email, string Password, Guid EmployeeId, string[] Roles);

    // Demo logins <- seed/demo/logins.json, for the demo company that Employees seeds (same fixed EmployeeIds).
    // Only when Seed:Demo is true AND no login is linked to an employee yet: on a real install this never runs.
    // Their password is public on purpose (README): demo data only, switched off in docker-compose.prod.yml.
    private static async Task SeedDemoLoginsAsync(UserManager<ApplicationUser> userManager, SeedFiles seed)
    {
        if (!seed.DemoEnabled || await userManager.Users.AnyAsync(u => u.EmployeeId != null))
            return;

        foreach (var login in await seed.DemoAsync<DemoLogin>("logins.json"))
        {
            var user = new ApplicationUser { UserName = login.Email, Email = login.Email, EmailConfirmed = true, EmployeeId = login.EmployeeId };
            var result = await userManager.CreateAsync(user, login.Password);
            if (!result.Succeeded)
                throw new InvalidOperationException($"Could not seed {login.Email}: {string.Join(", ", result.Errors.Select(e => e.Description))}");

            await userManager.AddToRolesAsync(user, login.Roles);
        }
    }

    private static async Task CreateUserAsync(UserManager<ApplicationUser> userManager, string? email, string? password, string role)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            return; // not configured: skip

        if (await userManager.FindByEmailAsync(email) is not null)
            return; // already there

        var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new InvalidOperationException($"Could not seed {email}: {string.Join(", ", result.Errors.Select(e => e.Description))}");

        await userManager.AddToRoleAsync(user, role);
    }
}
