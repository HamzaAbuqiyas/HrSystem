using BuildingBlocks.Observability;
using System.Threading.RateLimiting;
using BuildingBlocks.Auth;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// OpenTelemetry: traces, metrics and logs -> the .NET Aspire dashboard.
builder.AddObservability("yarp-gateway");

// THE GATEWAY: the only door from the outside. It reads the "ReverseProxy" section of appsettings.json:
//   Routes   = which URLs we accept (e.g. /api/leaves/...)
//   Clusters = where to send them (the Leave service address)
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

// Auth at the gateway: a request without a valid JWT is stopped HERE (401), before it reaches a service.
// The services still check the token and the roles themselves (defense in depth).
builder.Services.AddJwtAuthentication(builder.Configuration);

// Rate limiting: each client IP gets 100 requests per 10 seconds. More -> 429 Too Many Requests.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("fixed", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = builder.Configuration.GetValue("RateLimiting:PermitLimit", 100),
                Window = TimeSpan.FromSeconds(10),
                QueueLimit = 0
            }));
});

var app = builder.Build();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => "HrSystem API Gateway").AllowAnonymous();
app.MapReverseProxy();

app.Run();
