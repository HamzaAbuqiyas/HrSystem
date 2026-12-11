using System.Security.Claims;
using BuildingBlocks.Auth;

namespace Leave.Api.Common;

// One rule, used by several slices:
// a normal employee can only see / ask / cancel THEIR OWN leaves (the employee_id inside their token).
// Managers and admins can act for anyone.
public static class LeaveAccess
{
    public static bool CanActFor(this ClaimsPrincipal user, Guid employeeId) =>
        user.IsInRole(Roles.Manager)
        || user.IsInRole(Roles.Admin)
        || user.FindFirstValue(HrClaims.EmployeeId) == employeeId.ToString();
}
