using System.Text.Json;
using Marten;
using MassTransit;

namespace Leave.Api.Common.Outbox;

// Every 2 seconds: take the unsent outbox messages (oldest first), publish them to RabbitMQ, mark them as sent.
// RabbitMQ down? The message stays unsent and is retried on the next round: nothing is lost.
// A message can be sent TWICE (published, then the app crashes before "sent" is saved): that's why consumers
// are idempotent (they remember the event Id). "At least once" delivery.
public class OutboxPublisher(IDocumentStore store, IBus bus, ILogger<OutboxPublisher> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await PublishPendingAsync(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException) { logger.LogWarning(ex, "Outbox round failed, will retry"); }
            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task PublishPendingAsync(CancellationToken ct)
    {
        await using var session = store.LightweightSession();
        var pending = await session.Query<OutboxMessage>().Where(m => m.SentAtUtc == null)
            .OrderBy(m => m.CreatedAtUtc).Take(50).ToListAsync(ct);

        foreach (var message in pending)
        {
            try
            {
                var type = Type.GetType(message.MessageType, throwOnError: true)!;
                await bus.Publish(JsonSerializer.Deserialize(message.Body, type)!, type, ct);
                message.SentAtUtc = DateTimeOffset.UtcNow;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                message.Attempts++;
                message.LastError = ex.GetBaseException().Message;
                logger.LogWarning("Outbox message {Id} not sent (attempt {Attempts}): {Error}", message.Id, message.Attempts, message.LastError);
                session.Store(message);
                break; // keep the ORDER: don't send newer messages before this one
            }
            session.Store(message);
        }

        // Save "sent" FIRST and ALONE: if this fails, the messages are sent again (duplicates), so nothing else may break it.
        await session.SaveChangesAsync(ct);
        await DeleteOldAsync(ct);
    }

    // Housekeeping, separate and optional: sent messages are kept 7 days (useful to debug), then deleted.
    private async Task DeleteOldAsync(CancellationToken ct)
    {
        try
        {
            await using var session = store.LightweightSession();
            var limit = DateTimeOffset.UtcNow.AddDays(-7);
            session.DeleteWhere<OutboxMessage>(m => m.SentAtUtc != null && m.SentAtUtc < limit);
            await session.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { logger.LogWarning(ex, "Outbox cleanup failed (harmless)"); }
    }
}
