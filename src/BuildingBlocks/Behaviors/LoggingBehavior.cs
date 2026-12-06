using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Behaviors;

// The second guard: writes down every request, and how long it took.
// We log only the request NAME, never its data (it can contain personal data like emails).
public class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    private const int SlowRequestSeconds = 3;

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;

        logger.LogInformation("[START] {Request}", requestName);
        var timer = Stopwatch.StartNew();

        var response = await next(); // go to the next guard, then the handler

        timer.Stop();

        if (timer.Elapsed.TotalSeconds > SlowRequestSeconds)
            logger.LogWarning("[SLOW] {Request} took {Seconds:0.0} seconds", requestName, timer.Elapsed.TotalSeconds);

        logger.LogInformation("[END] {Request} in {Milliseconds} ms", requestName, timer.ElapsedMilliseconds);
        return response;
    }
}
