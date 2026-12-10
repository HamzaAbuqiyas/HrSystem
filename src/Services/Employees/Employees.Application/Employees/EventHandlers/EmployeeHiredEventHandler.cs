using BuildingBlocks.Messaging.Events;
using Employees.Domain.Events;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Employees.Application.Employees.EventHandlers;

// Domain event (inside Employees)  ->  integration event (to RabbitMQ, for other services).
public class EmployeeHiredEventHandler(IPublishEndpoint publishEndpoint, ILogger<EmployeeHiredEventHandler> logger)
    : INotificationHandler<EmployeeHired>
{
    public async Task Handle(EmployeeHired domainEvent, CancellationToken cancellationToken)
    {
        logger.LogInformation("Domain event handled: {DomainEvent}", domainEvent.GetType().Name);

        await publishEndpoint.Publish(new EmployeeCreatedIntegrationEvent(
            domainEvent.EmployeeId.Value,
            domainEvent.FirstName,
            domainEvent.LastName,
            domainEvent.Email,
            domainEvent.DepartmentId), cancellationToken);
    }
}
