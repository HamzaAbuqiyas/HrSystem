using BuildingBlocks.Messaging.Events;
using Employees.Domain.Events;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Employees.Application.Employees.EventHandlers;

public class EmployeeDeactivatedEventHandler(IPublishEndpoint publishEndpoint, ILogger<EmployeeDeactivatedEventHandler> logger)
    : INotificationHandler<EmployeeDeactivated>
{
    public async Task Handle(EmployeeDeactivated domainEvent, CancellationToken cancellationToken)
    {
        logger.LogInformation("Domain event handled: {DomainEvent}", domainEvent.GetType().Name);

        await publishEndpoint.Publish(
            new EmployeeDeactivatedIntegrationEvent(domainEvent.EmployeeId.Value, domainEvent.FullName), cancellationToken);
    }
}
