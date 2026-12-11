using BuildingBlocks.Messaging.Events;
using Employees.Domain.Events;
using MassTransit;
using MediatR;

namespace Employees.Application.Employees.EventHandlers;

// Domain event -> integration event (saved in the Outbox, then RabbitMQ -> Notifications emails the employee).
public class PerformanceReviewSubmittedEventHandler(IPublishEndpoint publishEndpoint) : INotificationHandler<PerformanceReviewSubmitted>
{
    public Task Handle(PerformanceReviewSubmitted e, CancellationToken cancellationToken) =>
        publishEndpoint.Publish(new PerformanceReviewSubmittedIntegrationEvent(e.ReviewId, e.EmployeeId.Value, e.Year, e.Quarter, e.ReviewerName),
            cancellationToken);
}
