using Microsoft.AspNetCore.Identity;

namespace Identity.Api.Models;

// IdentityUser already has Id, Email, PasswordHash, lockout... We add one link:
// which Employees record this login belongs to (null for admins / service accounts).
public class ApplicationUser : IdentityUser
{
    public Guid? EmployeeId { get; set; }
}
