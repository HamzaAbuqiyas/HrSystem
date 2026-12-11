using System.Security.Claims;
using BuildingBlocks.Auth;
using Identity.Api.Models;
using Identity.Api.Services;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace Identity.Api.Endpoints;

public record RegisterRequest(string Email, string Password, Guid? EmployeeId);
public record LoginRequest(string Email, string Password);
public record RefreshRequest(string RefreshToken);
public record AssignRoleRequest(string Role);
public record ForgotPasswordRequest(string Email);
public record ResetPasswordRequest(string Email, string Token, string NewPassword);
public record UserResponse(string Id, string Email, Guid? EmployeeId, IList<string> Roles);

public static class AuthEndpoints
{
    private static async Task<AuthResponse> CreateAuthResponseAsync(ApplicationUser user, UserManager<ApplicationUser> userManager,
        TokenService tokens, RefreshTokenService refreshTokens, CancellationToken ct)
    {
        var roles = await userManager.GetRolesAsync(user);
        var access = tokens.CreateToken(user, roles);
        var refresh = await refreshTokens.IssueAsync(user.Id, ct);
        return new AuthResponse(access.AccessToken, access.ExpiresAtUtc, refresh.Token, refresh.ExpiresAtUtc);
    }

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
        group.MapPost("/login", async (LoginRequest request, UserManager<ApplicationUser> userManager, TokenService tokens, RefreshTokenService refreshTokens, CancellationToken ct) =>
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
            return Results.Ok(await CreateAuthResponseAsync(user, userManager, tokens, refreshTokens, ct));
        }).AllowAnonymous();

        // POST /api/auth/refresh  { refreshToken }  -> a NEW access token + a NEW refresh token (the old one dies).
        // Anonymous: the access token is probably expired, that's the whole point.
        group.MapPost("/refresh", async (RefreshRequest request, UserManager<ApplicationUser> userManager, TokenService tokens,
            RefreshTokenService refreshTokens, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.RefreshToken))
                return Results.Unauthorized();

            var rotated = await refreshTokens.RotateAsync(request.RefreshToken, ct);
            if (rotated is null)
                return Results.Unauthorized();

            var user = await userManager.FindByIdAsync(rotated.Value.UserId);
            if (user is null || await userManager.IsLockedOutAsync(user))
                return Results.Unauthorized();

            // Roles are read AGAIN: a new role (or a removed one) shows up at the next refresh.
            var roles = await userManager.GetRolesAsync(user);
            var access = tokens.CreateToken(user, roles);
            return Results.Ok(new AuthResponse(access.AccessToken, access.ExpiresAtUtc, rotated.Value.NewToken.Token, rotated.Value.NewToken.ExpiresAtUtc));
        }).AllowAnonymous();

        // POST /api/auth/logout  { refreshToken }  -> that refresh token stops working.
        group.MapPost("/logout", async (RefreshRequest request, RefreshTokenService refreshTokens, CancellationToken ct) =>
        {
            if (!string.IsNullOrWhiteSpace(request.RefreshToken))
                await refreshTokens.RevokeAsync(request.RefreshToken, ct);
            return Results.NoContent();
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

        // POST /api/auth/forgot-password  { email }  -> ALWAYS 202 with the same text.
        // Answering "no such email" would let anyone test which emails have an account (user enumeration).
        group.MapPost("/forgot-password", (ForgotPasswordRequest request, PasswordResetQueue queue) =>
        {
            if (!string.IsNullOrWhiteSpace(request.Email) && request.Email.Length <= 256)
                queue.Enqueue(request.Email.Trim());
            return Results.Accepted(value: new { message = "If an account exists for this email, a reset link is on its way." });
        }).AllowAnonymous();

        // POST /api/auth/reset-password  { email, token, newPassword }  -> 204, or 400 "invalid or expired link".
        group.MapPost("/reset-password", async (ResetPasswordRequest request, UserManager<ApplicationUser> userManager,
            RefreshTokenService refreshTokens, CancellationToken ct) =>
        {
            var invalidLink = Results.Problem("This reset link is invalid or has expired. Ask for a new one.", statusCode: StatusCodes.Status400BadRequest);

            var user = string.IsNullOrWhiteSpace(request.Email) ? null : await userManager.FindByEmailAsync(request.Email);
            if (user is null || !TryDecode(request.Token, out var token))
                return invalidLink; // unknown email: the SAME answer as a bad token

            // Checks the token FIRST, then the password rules, then saves the new hash + a new security stamp.
            var result = await userManager.ResetPasswordAsync(user, token, request.NewPassword);
            if (!result.Succeeded)
            {
                if (result.Errors.Any(e => e.Code == "InvalidToken"))
                    return invalidLink;
                // Token was valid: now it's safe to say what's wrong with the password (too short, ...).
                return Results.ValidationProblem(result.Errors.GroupBy(e => e.Code).ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray()));
            }

            // New password = start clean: unlock the account and log out every device (refresh tokens revoked).
            await userManager.SetLockoutEndDateAsync(user, null);
            await userManager.ResetAccessFailedCountAsync(user);
            await refreshTokens.RevokeAllAsync(user.Id, ct);
            return Results.NoContent();
        }).AllowAnonymous();
    }

    private static bool TryDecode(string? urlToken, out string token)
    {
        token = "";
        if (string.IsNullOrWhiteSpace(urlToken)) return false;
        try { token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(urlToken)); return true; }
        catch (FormatException) { return false; }
    }
}
