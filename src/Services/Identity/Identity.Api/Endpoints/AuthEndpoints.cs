using System.Security.Claims;
using BuildingBlocks.Auth;
using Identity.Api.Models;
using Identity.Api.Services;
using Microsoft.AspNetCore.Identity;

namespace Identity.Api.Endpoints;

public record RegisterRequest(string Email, string Password, Guid? EmployeeId);
public record LoginRequest(string Email, string Password);
public record AssignRoleRequest(string Role);
public record UserResponse(string Id, string Email, Guid? EmployeeId, IList<string> Roles);

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth");

        // POST /api/auth/register  (Admin) -> a new login with the "Employee" role.
        // Admin only: HR creates the logins. Otherwise anyone could register with someone else's EmployeeId.
        group.MapPost("/register", async (RegisterRequest request, UserManager<ApplicationUser> userManager) =>
        {
            var user = new ApplicationUser { UserName = request.Email, Email = request.Email, EmployeeId = request.EmployeeId };
            var result = await userManager.CreateAsync(user, request.Password); // hashes the password

            if (!result.Succeeded)
                return Results.ValidationProblem(result.Errors.GroupBy(e => e.Code).ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray()));

            await userManager.AddToRoleAsync(user, Roles.Employee);
            return Results.Created($"/api/auth/users/{user.Id}", new UserResponse(user.Id, user.Email!, user.EmployeeId, [Roles.Employee]));
        }).RequireAuthorization(Policies.AdminOnly);

        // POST /api/auth/login  -> a JWT
        group.MapPost("/login", async (LoginRequest request, UserManager<ApplicationUser> userManager, TokenService tokens) =>
        {
            var user = await userManager.FindByEmailAsync(request.Email);

            // Same answer for "no such user" and "wrong password": don't tell attackers which emails exist.
            if (user is null || await userManager.IsLockedOutAsync(user))
                return Results.Unauthorized();

            if (!await userManager.CheckPasswordAsync(user, request.Password))
            {
                await userManager.AccessFailedAsync(user); // 5 failures -> locked for a while
                return Results.Unauthorized();
            }

            await userManager.ResetAccessFailedCountAsync(user);
            var roles = await userManager.GetRolesAsync(user);
            return Results.Ok(tokens.CreateToken(user, roles));
        }).AllowAnonymous();

        // GET /api/auth/me  -> who am I? (needs a token)
        group.MapGet("/me", (ClaimsPrincipal user) => Results.Ok(new
        {
            Id = user.FindFirstValue("sub"),
            Email = user.FindFirstValue("email"),
            EmployeeId = user.FindFirstValue(HrClaims.EmployeeId),
            Roles = user.FindAll("role").Select(c => c.Value)
        }));

        // GET /api/auth/users  (Admin)
        group.MapGet("/users", async (UserManager<ApplicationUser> userManager) =>
        {
            var users = userManager.Users.OrderBy(u => u.Email).ToList();
            var result = new List<UserResponse>();
            foreach (var u in users)
                result.Add(new UserResponse(u.Id, u.Email!, u.EmployeeId, await userManager.GetRolesAsync(u)));
            return Results.Ok(result);
        }).RequireAuthorization(Policies.AdminOnly);

        // POST /api/auth/users/{id}/roles  (Admin) -> e.g. make someone a Manager
        group.MapPost("/users/{id}/roles", async (string id, AssignRoleRequest request, UserManager<ApplicationUser> userManager) =>
        {
            string[] allowed = [Roles.Admin, Roles.Manager, Roles.Employee];
            if (!allowed.Contains(request.Role))
                return Results.BadRequest($"Role must be one of: {string.Join(", ", allowed)}.");

            var user = await userManager.FindByIdAsync(id);
            if (user is null)
                return Results.NotFound();

            if (!await userManager.IsInRoleAsync(user, request.Role))
                await userManager.AddToRoleAsync(user, request.Role);

            return Results.NoContent();
        }).RequireAuthorization(Policies.AdminOnly);
    }
}
