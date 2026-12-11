using System.Net.Http.Json;
using System.Security.Claims;
using BuildingBlocks.Auth;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Http;

// "Who reports to this manager?" The Employees service owns that answer (Employee.ManagerId),
// so other services ASK it over HTTP instead of keeping their own copy.
public interface IEmployeeDirectory
{
    Task<IReadOnlySet<Guid>> GetDirectReportsAsync(Guid managerEmployeeId, CancellationToken ct = default);
}

internal sealed class EmployeeDirectory(HttpClient http) : IEmployeeDirectory
{
    private sealed record EmployeeRow(Guid Id, Guid? ManagerId);

    public async Task<IReadOnlySet<Guid>> GetDirectReportsAsync(Guid managerEmployeeId, CancellationToken ct = default)
    {
        // The filter runs in the Employees DATABASE (?managerId=): ~20 rows come back, not the whole company.
        // (Load test, 5,000 people: downloading everyone for every approval was one of the bottlenecks.)
        var employees = await http.GetFromJsonAsync<List<EmployeeRow>>($"api/employees?managerId={managerEmployeeId}", ct) ?? [];
        return employees.Where(e => e.ManagerId == managerEmployeeId).Select(e => e.Id).ToHashSet();
    }
}

// RESOURCE-BASED AUTHORIZATION: the role says "you are a manager"; THIS says "...of THIS employee".
public static class TeamAccess
{
    // Admin: anyone. Manager: only their direct reports. Nobody: themselves.
    public static async Task<bool> CanDecideForAsync(this IEmployeeDirectory directory, ClaimsPrincipal user, Guid employeeId, CancellationToken ct = default)
    {
        if (user.EmployeeId() == employeeId) return false;
        if (user.IsInRole(Roles.Admin)) return true;
        return user.EmployeeId() is { } me && (await directory.GetDirectReportsAsync(me, ct)).Contains(employeeId);
    }

    public static IServiceCollection AddEmployeeDirectory(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddTransient<ForwardTokenHandler>();
        services.AddHttpClient<IEmployeeDirectory, EmployeeDirectory>(c =>
                c.BaseAddress = new Uri(configuration["ApiSettings:EmployeesUrl"] ?? throw new InvalidOperationException("ApiSettings:EmployeesUrl is missing")))
            .AddHttpMessageHandler<ForwardTokenHandler>()
            .AddStandardResilienceHandler();
        return services;
    }
}
