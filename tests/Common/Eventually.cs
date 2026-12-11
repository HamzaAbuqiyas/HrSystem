namespace HrSystem.Tests.Common;

// Messages are handled in the background: poll until the RESULT is there (or give up after a timeout).
// More reliable than the harness's own waiting, which stops once the harness has been idle for a while.
public static class Eventually
{
    public static async Task<T> GetAsync<T>(Func<Task<T>> read, Func<T, bool> isDone, TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(15));
        while (true)
        {
            var value = await read();
            if (isDone(value) || DateTime.UtcNow > deadline) return value;
            await Task.Delay(100);
        }
    }

    public static Task<bool> TrueAsync(Func<bool> condition, TimeSpan? timeout = null) =>
        GetAsync(() => Task.FromResult(condition()), done => done, timeout);
}
