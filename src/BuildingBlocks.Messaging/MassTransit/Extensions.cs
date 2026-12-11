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
        Action<IBusRegistrationConfigurator>? configure = null,
        Action<IBusRegistrationContext, IRabbitMqBusFactoryConfigurator>? configureBus = null)
    {
        services.AddMassTransit(config =>
        {
            // Queue names in kebab-case, PREFIXED with the service: "notifications-employee-created", "onboarding-employee-created".
            // Without the prefix, two services with a consumer of the same class name share ONE queue -> they become
            // competing consumers and each event reaches only one of them (publish/subscribe needs one queue PER service).
            var service = (consumersAssembly ?? Assembly.GetEntryAssembly())?.GetName().Name?.Split('.')[0].ToLowerInvariant();
            config.SetEndpointNameFormatter(new KebabCaseEndpointNameFormatter(service, includeNamespace: false));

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

                // A consumer that throws is retried 3 times (1s, 3s, 5s) before the message goes to an "_error" queue.
                rabbit.UseMessageRetry(retry => retry.Intervals(1000, 3000, 5000));

                configureBus?.Invoke(context, rabbit); // extra setup, e.g. the idempotency filter in Notifications

                // Creates one queue per consumer and binds it to the event's exchange.
                rabbit.ConfigureEndpoints(context);
            });
        });

        return services;
    }
}
