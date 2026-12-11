using BuildingBlocks.Data;
using Audit.Api.Consumers;
using Audit.Api.Data;
using Audit.Api.Endpoints;
using BuildingBlocks.Auth;
using BuildingBlocks.Exceptions.Handler;
using BuildingBlocks.Messaging.Events;
using BuildingBlocks.Messaging.MassTransit;
using BuildingBlocks.Observability;
using MassTransit;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddObservability("audit-api");

var postgres = builder.Configuration.GetConnectionString("AuditDb")!;
builder.Services.AddDbContext<AuditContext>(o => o.UseNpgsql(postgres));

// Every concrete IntegrationEvent type in the Messaging assembly -> AuditConsumer<ThatType>, all on ONE queue "audit-events".
// Add a new event tomorrow: it is audited automatically, no code change here.
var eventTypes = typeof(IntegrationEvent).Assembly.GetTypes()
    .Where(t => t is { IsAbstract: false, IsClass: true } && typeof(IntegrationEvent).IsAssignableFrom(t))
    .ToList();

builder.Services.AddMessageBroker(builder.Configuration, configure: bus =>
{
    foreach (var eventType in eventTypes)
        bus.AddConsumer(typeof(AuditConsumer<>).MakeGenericType(eventType), typeof(AuditConsumerDefinition<>).MakeGenericType(eventType));
});

builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddExceptionHandler<CustomExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks().AddNpgSql(postgres);

var app = builder.Build();
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AuditContext>().MigrateWithRetryAsync();
}

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapAuditEndpoints();
app.MapHealthChecks("/health").AllowAnonymous();
app.Run();
