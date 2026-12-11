using BuildingBlocks.Data;
using System.Text.Json.Serialization;
using Assets.Api.Data;
using Assets.Api.Endpoints;
using BuildingBlocks.Auth;
using BuildingBlocks.Exceptions.Handler;
using BuildingBlocks.Messaging.MassTransit;
using BuildingBlocks.Observability;
using BuildingBlocks.ReferenceData;
using BuildingBlocks.Seeding;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddObservability("assets-api");

var postgres = builder.Configuration.GetConnectionString("AssetsDb")!;
builder.Services.AddDbContext<AssetsContext>(o => o.UseNpgsql(postgres));
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Only CONSUMES (EmployeeDeactivated): no outbox needed, it publishes nothing.
builder.Services.AddMessageBroker(builder.Configuration, typeof(Program).Assembly);

builder.Services.AddSeedFiles();
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddExceptionHandler<CustomExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks().AddNpgSql(postgres);

var app = builder.Build();
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AssetsContext>();
    await db.MigrateWithRetryAsync();
    await db.SeedReferenceDataAsync(scope.ServiceProvider.GetRequiredService<SeedFiles>(), "assets.json"); // empty lists <- seed/reference
}

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapAssetEndpoints();
app.MapReferenceData<AssetsContext>("/api/assets", "AssetType"); // admin Settings
app.MapHealthChecks("/health").AllowAnonymous();
app.Run();
