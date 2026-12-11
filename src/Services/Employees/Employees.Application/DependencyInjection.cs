using Microsoft.Extensions.DependencyInjection.Extensions;
using BuildingBlocks.Behaviors;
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
        services.TryAddSingleton(TimeProvider.System); // "now", replaceable in tests
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        // Mapster: load the special mapping rules (classes that implement IRegister, e.g. EmployeeMappingConfig).
        TypeAdapterConfig.GlobalSettings.Scan(typeof(DependencyInjection).Assembly);

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
            // The guards run in THIS order, before the handler:
            cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));    // 1. write down the request + time (also logs rejected ones)
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>)); // 2. check the rules
        });
        return services;
    }
}
