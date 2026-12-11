using System.Security.Claims;

namespace BuildingBlocks.Auth;

// "Who is calling?" in one line, for every service: user.EmployeeId(), user.Email().
public static class ClaimsPrincipalExtensions
{
    public static Guid? EmployeeId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(HrClaims.EmployeeId), out var id) ? id : null;

    public static string Email(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.Email) ?? user.FindFirstValue("email") ?? "unknown";

    public static bool IsManagerOrAdmin(this ClaimsPrincipal user) => user.IsInRole(Roles.Manager) || user.IsInRole(Roles.Admin);
}
