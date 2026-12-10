using System.Reflection;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Messaging.MassTransit;

public static class Extensions
{
    // One line in each service: services.AddMessageBroker(configuration, [assembly with consumers]).
    // Publishers pass no assembly. Consumers (e.g. Notifications) pass their own assembly.
    public static IServiceCollection AddMessageBroker(
        this IServiceCollection services,
        IConfiguration configuration,
        Assembly? consumersAssembly = null,
        Action<IBusRegistrationConfigurator>? configure = null)
    {
        services.AddMassTransit(config =>
        {
            // Queue names like "leave-approved-integration-event" instead of "LeaveApprovedIntegrationEvent".
            config.SetKebabCaseEndpointNameFormatter();

            if (consumersAssembly is not null)
                config.AddConsumers(consumersAssembly);

            configure?.Invoke(config); // extra setup, e.g. the Outbox in Employees

            config.UsingRabbitMq((context, rabbit) =>
            {
                rabbit.Host(new Uri(configuration["MessageBroker:Host"]!), host =>
                {
                    host.Username(configuration["MessageBroker:UserName"]!);
                    host.Password(configuration["MessageBroker:Password"]!);
                });

                // Creates one queue per consumer and binds it to the event's exchange.
                rabbit.ConfigureEndpoints(context);
            });
        });

        return services;
    }
}
