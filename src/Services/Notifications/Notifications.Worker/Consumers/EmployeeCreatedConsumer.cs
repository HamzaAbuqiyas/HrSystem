using BuildingBlocks.Messaging.Events;
using MassTransit;
using Notifications.Worker.Senders;

namespace Notifications.Worker.Consumers;

// MassTransit calls Consume() each time an EmployeeCreated message arrives in our queue.
// The event already has the email, so no HTTP call is needed.
public class EmployeeCreatedConsumer(INotificationSender sender) : IConsumer<EmployeeCreatedIntegrationEvent>
{
    public Task Consume(ConsumeContext<EmployeeCreatedIntegrationEvent> context)
    {
        var e = context.Message;
        return sender.SendAsync(e.Email, "Welcome to the company!",
            $"Hi {e.FirstName}, welcome aboard.", context.CancellationToken);
    }
}
