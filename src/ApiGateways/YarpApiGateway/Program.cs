using BuildingBlocks.Observability;
using System.Threading.RateLimiting;
using BuildingBlocks.Auth;
using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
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

// Behind nginx, every request comes FROM nginx: without this, all users share ONE rate-limit bucket.
// nginx puts the real client IP in X-Forwarded-For. We trust that header only from private (Docker) networks,
// so a client on the internet can't fake its IP to dodge the limit.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
    foreach (var network in new[] { "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "127.0.0.0/8" })
        options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
});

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

app.UseForwardedHeaders(); // FIRST: RemoteIpAddress = the real client from here on
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => "HrSystem API Gateway").AllowAnonymous();
app.MapReverseProxy();

app.Run();
