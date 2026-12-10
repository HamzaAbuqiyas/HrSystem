namespace BuildingBlocks.Auth;

// The role names written inside the JWT by the Identity service.
public static class Roles
{
    public const string Admin = "Admin";
    public const string Manager = "Manager";
    public const string Employee = "Employee";
    public const string Service = "Service";   // other services (e.g. Notifications), not people
}

// Named rules ("policies") used with [Authorize(Policy = ...)] or .RequireAuthorization(...).
public static class Policies
{
    public const string AdminOnly = "AdminOnly";
    public const string ManagerOrAdmin = "ManagerOrAdmin";
}

// Custom claim names inside our tokens.
public static class HrClaims
{
    public const string EmployeeId = "employee_id";   // links a login to an Employees record
}
