using Employees.Application.Employees;
using Microsoft.Extensions.DependencyInjection;

namespace Employees.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<EmployeeService>();
        services.AddScoped<EmployeeRules>(); // shared business rules for Create + Update
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
        return services;
    }
}
