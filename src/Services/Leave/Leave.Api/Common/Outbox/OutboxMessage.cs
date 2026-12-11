using System.Text.Json;
using Marten;

namespace Leave.Api.Common.Outbox;

// THE OUTBOX PATTERN (hand-made, because MassTransit's outbox doesn't support Marten):
// the event is SAVED as a document in the SAME database transaction as the leave.
// So "leave saved but event lost" can't happen any more: both are saved, or neither.
// OutboxPublisher (a background service) sends the saved messages to RabbitMQ afterwards.
public class OutboxMessage
{
    public Guid Id { get; set; }
    public string MessageType { get; set; } = string.Empty;   // e.g. "BuildingBlocks.Messaging.Events.LeaveApprovedIntegrationEvent, BuildingBlocks.Messaging"
    public string Body { get; set; } = string.Empty;          // the event as JSON
    // DateTimeOffset, not DateTime: Npgsql refuses to compare a UTC DateTime with Marten's timestamp (we hit that bug).
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? SentAtUtc { get; set; }             // null = not sent yet
    public int Attempts { get; set; }
    public string? LastError { get; set; }
}

public static class OutboxSessionExtensions
{
    // Use INSTEAD of IPublishEndpoint.Publish: the message is sent after SaveChangesAsync commits.
    public static void PublishLater(this IDocumentSession session, object message) =>
        session.Store(new OutboxMessage
        {
            Id = Guid.NewGuid(),
            MessageType = message.GetType().AssemblyQualifiedName!,
            Body = JsonSerializer.Serialize(message, message.GetType()),
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
}
