using BuildingBlocks.Messaging.Events;
using MassTransit;
using StackExchange.Redis;

namespace Notifications.Worker.Idempotency;

// RabbitMQ guarantees "AT LEAST once": the same message can arrive twice
// (e.g. the worker crashed before saying "done", or the Outbox sent it again).
// This filter runs BEFORE every consumer and makes it IDEMPOTENT: same event twice -> handled once.
//
// How: Redis "SET key NX" = "set only if it does NOT exist yet". Only the first delivery wins.
public class IdempotentConsumeFilter<T>(IConnectionMultiplexer redis, ILogger<IdempotentConsumeFilter<T>> logger)
    : IFilter<ConsumeContext<T>> where T : class
{
    private static readonly TimeSpan RememberFor = TimeSpan.FromDays(7);

    public async Task Send(ConsumeContext<T> context, IPipe<ConsumeContext<T>> next)
    {
        // Our integration events carry their own Id. Otherwise use MassTransit's message id.
        var eventId = context.Message is IntegrationEvent integrationEvent
            ? integrationEvent.Id
            : context.MessageId ?? Guid.NewGuid();

        // One key per queue (= per consumer) and per event.
        var key = $"processed:{context.ReceiveContext.InputAddress.AbsolutePath.Trim('/')}:{eventId}";
        var database = redis.GetDatabase();

        if (!await database.StringSetAsync(key, "1", RememberFor, When.NotExists))
        {
            logger.LogWarning("Duplicate {MessageType} {EventId} skipped", typeof(T).Name, eventId);
            return; // already handled: do nothing
        }

        try
        {
            await next.Send(context);
        }
        catch
        {
            await database.KeyDeleteAsync(key); // failed: forget it, so the retry can handle it
            throw;
        }
    }

    public void Probe(ProbeContext context) => context.CreateFilterScope("idempotency");
}
