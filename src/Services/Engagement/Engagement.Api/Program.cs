using BuildingBlocks.Data;
using System.Text.Json.Serialization;
using BuildingBlocks.Auth;
using BuildingBlocks.Exceptions.Handler;
using BuildingBlocks.Messaging.MassTransit;
using BuildingBlocks.Observability;
using BuildingBlocks.ReferenceData;
using BuildingBlocks.Seeding;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Engagement.Api.Data;
using Engagement.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);
builder.AddObservability("engagement-api");

var postgres = builder.Configuration.GetConnectionString("EngagementDb")!;
builder.Services.AddDbContext<EngagementContext>(o => o.UseNpgsql(postgres));
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));


builder.Services.AddMessageBroker(builder.Configuration, configure: bus =>
    bus.AddEntityFrameworkOutbox<EngagementContext>(o => { o.UsePostgres(); o.UseBusOutbox(); o.QueryDelay = TimeSpan.FromSeconds(1); }));

builder.Services.AddSeedFiles();
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddExceptionHandler<CustomExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks().AddNpgSql(postgres);

var app = builder.Build();
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EngagementContext>();
    await db.MigrateWithRetryAsync();
    await db.SeedReferenceDataAsync(scope.ServiceProvider.GetRequiredService<SeedFiles>(), "engagement.json"); // empty lists <- seed/reference
}

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapEngagementEndpoints();
app.MapReferenceData<EngagementContext>("/api/engagement", "AnnouncementCategory"); // admin Settings
app.MapHealthChecks("/health").AllowAnonymous();
app.Run();
