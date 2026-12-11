using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Data;

// At startup the database container may still be starting or recovering (e.g. right after Docker restarts).
// Without this, MigrateAsync fails once and the whole service crashes. With it, the service WAITS:
// it retries with exponential backoff (2s, 4s, 8s... max 30s) and only gives up after ~3 minutes.
public static class DatabaseStartup
{
    public static async Task MigrateWithRetryAsync(this DbContext db, int maxAttempts = 10, CancellationToken ct = default)
    {
        var logger = db.GetService<ILoggerFactory>().CreateLogger(nameof(DatabaseStartup));
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await db.Database.MigrateAsync(ct);
                if (attempt > 1) logger.LogInformation("Database ready after {Attempts} attempts", attempt);
                return;
            }
            catch (Exception ex) when (attempt < maxAttempts && ex is not OperationCanceledException)
            {
                var delay = TimeSpan.FromSeconds(Math.Min(30, Math.Pow(2, attempt)));
                logger.LogWarning("Database not ready ({Error}). Attempt {Attempt}/{Max}, retrying in {Delay}s",
                    ex.GetBaseException().Message, attempt, maxAttempts, delay.TotalSeconds);
                await Task.Delay(delay, ct);
            }
        }
    }
}
