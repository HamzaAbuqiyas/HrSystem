using Employees.Application.Common.Behaviors;
using Employees.Application.Employees;
using FluentValidation;
using Mapster;
using Microsoft.Extensions.DependencyInjection;

namespace Employees.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<EmployeeRules>(); 
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        // Mapster: load the special mapping rules (classes that implement IRegister, e.g. EmployeeMappingConfig).
        TypeAdapterConfig.GlobalSettings.Scan(typeof(DependencyInjection).Assembly);

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });
        return services;
    }
}
