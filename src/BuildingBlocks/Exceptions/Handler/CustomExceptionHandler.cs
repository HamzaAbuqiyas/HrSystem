using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Exceptions.Handler;

// The global catcher: EVERY exception that flies out of a service ends here,
// and the client always gets a clean ProblemDetails answer.
public class CustomExceptionHandler(ILogger<CustomExceptionHandler> logger, IHostEnvironment environment) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ProblemDetails problem = exception switch
        {
            // The client's mistakes (4xx)
            ValidationException validationException => new ValidationProblemDetails(
                validationException.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()))
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed"
            },
            BadRequestException => new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Bad request",
                Detail = exception.Message
            },
            // ASP.NET couldn't read the request (e.g. broken JSON in a Minimal API). It already knows the right code (400...).
            BadHttpRequestException badHttpRequest => new ProblemDetails
            {
                Status = badHttpRequest.StatusCode,
                Title = "Bad request",
                Detail = "The request could not be read. Check the JSON body and the parameters."
            },
            NotFoundException => new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Not found",
                Detail = exception.Message
            },

            // Anything else = the server broke (5xx). Never show the real message outside Development.
            _ => new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Something went wrong",
                Detail = environment.IsDevelopment() ? exception.Message : null
            }
        };

        if (problem.Status >= 500)
            logger.LogError(exception, "Unhandled exception");
        else
            logger.LogWarning("Request failed: {Title} - {Message}", problem.Title, exception.Message);

        problem.Instance = httpContext.Request.Path;
        problem.Extensions["traceId"] = httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = problem.Status!.Value;
        // "object" so the JSON writer uses the REAL type (ValidationProblemDetails keeps its "errors").
        await httpContext.Response.WriteAsJsonAsync<object>(problem, options: null, contentType: "application/problem+json", cancellationToken);

        return true; // always handled: this is the last catcher
    }
}
