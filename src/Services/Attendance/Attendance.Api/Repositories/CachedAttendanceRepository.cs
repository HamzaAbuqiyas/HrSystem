using System.Text.Json;
using Attendance.Api.Models;
using Microsoft.Extensions.Caching.Distributed;

namespace Attendance.Api.Repositories;

// DECORATOR: implements the SAME interface and WRAPS the real repository.
// The endpoints don't know the cache exists (Proxy idea: same face, extra work in front).
//
// CACHE-ASIDE for reads:  1. look in Redis  2. miss? ask the real repository  3. store the answer in Redis.
// Writes go to the database, then REMOVE the old cached values so nobody reads stale data.
public class CachedAttendanceRepository(IAttendanceRepository inner, IDistributedCache cache, ILogger<CachedAttendanceRepository> logger)
    : IAttendanceRepository
{
    private static readonly DistributedCacheEntryOptions CacheFor10Minutes =
        new() { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10) };

    private static string EmployeeDayKey(Guid employeeId, DateOnly date) => $"attendance:{employeeId}:{date:yyyy-MM-dd}";
    private static string DayKey(DateOnly date) => $"attendance:day:{date:yyyy-MM-dd}";

    public async Task<AttendanceRecord?> GetForDayAsync(Guid employeeId, DateOnly date, CancellationToken cancellationToken = default)
    {
        var key = EmployeeDayKey(employeeId, date);
        var cached = await cache.GetStringAsync(key, cancellationToken);
        if (cached is not null)
        {
            logger.LogInformation("Cache HIT {Key}", key);
            return JsonSerializer.Deserialize<AttendanceRecord>(cached);
        }

        logger.LogInformation("Cache MISS {Key}", key);
        var record = await inner.GetForDayAsync(employeeId, date, cancellationToken);
        if (record is not null) // don't cache "nothing": a check-in may come any second
            await cache.SetStringAsync(key, JsonSerializer.Serialize(record), CacheFor10Minutes, cancellationToken);

        return record;
    }

    public async Task<IReadOnlyList<AttendanceRecord>> GetDayAsync(DateOnly date, CancellationToken cancellationToken = default)
    {
        var key = DayKey(date);
        var cached = await cache.GetStringAsync(key, cancellationToken);
        if (cached is not null)
        {
            logger.LogInformation("Cache HIT {Key}", key);
            return JsonSerializer.Deserialize<List<AttendanceRecord>>(cached)!;
        }

        logger.LogInformation("Cache MISS {Key}", key);
        var records = await inner.GetDayAsync(date, cancellationToken);
        await cache.SetStringAsync(key, JsonSerializer.Serialize(records), CacheFor10Minutes, cancellationToken);
        return records;
    }

    // Not cached: a COUNT on an indexed column is cheap, and the cached day list is thrown away on every check-in.
    public Task<int> CountDayAsync(DateOnly date, CancellationToken cancellationToken = default) =>
        inner.CountDayAsync(date, cancellationToken);

    // History ranges are not cached: rarely read, many possible ranges.
    public Task<IReadOnlyList<AttendanceRecord>> GetHistoryAsync(Guid employeeId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default) =>
        inner.GetHistoryAsync(employeeId, from, to, cancellationToken);

    public async Task AddAsync(AttendanceRecord record, CancellationToken cancellationToken = default)
    {
        await inner.AddAsync(record, cancellationToken);
        await InvalidateAsync(record, cancellationToken);
    }

    public async Task UpdateAsync(AttendanceRecord record, CancellationToken cancellationToken = default)
    {
        await inner.UpdateAsync(record, cancellationToken);
        await InvalidateAsync(record, cancellationToken);
    }

    private async Task InvalidateAsync(AttendanceRecord record, CancellationToken cancellationToken)
    {
        await cache.RemoveAsync(EmployeeDayKey(record.EmployeeId, record.Date), cancellationToken);
        await cache.RemoveAsync(DayKey(record.Date), cancellationToken);
    }
}
