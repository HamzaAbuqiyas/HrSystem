using Employees.Application.Departments;
using Employees.Application.Employees;
using Microsoft.Extensions.DependencyInjection;

namespace Employees.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<DepartmentService>();
        services.AddScoped<EmployeeService>();
        return services;
    }
}
