namespace BuildingBlocks.Messaging.Events;

// Base for every message that goes BETWEEN services through RabbitMQ.
// (A domain event stays INSIDE one service; an integration event is the public announcement.)
public abstract record IntegrationEvent
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public DateTime OccurredOnUtc { get; init; } = DateTime.UtcNow;
}
