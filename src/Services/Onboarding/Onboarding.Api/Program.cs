using BuildingBlocks.Data;
using System.Text.Json.Serialization;
using BuildingBlocks.Auth;
using BuildingBlocks.Exceptions.Handler;
using BuildingBlocks.Messaging.MassTransit;
using BuildingBlocks.Observability;
using BuildingBlocks.Seeding;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Onboarding.Api.Data;
using Onboarding.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);
builder.AddObservability("onboarding-api");

var postgres = builder.Configuration.GetConnectionString("OnboardingDb")!;
builder.Services.AddDbContext<OnboardingContext>(o => o.UseNpgsql(postgres));
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));


builder.Services.AddMessageBroker(builder.Configuration, typeof(Program).Assembly, configure: bus =>
    bus.AddEntityFrameworkOutbox<OnboardingContext>(o => { o.UsePostgres(); o.UseBusOutbox(); o.QueryDelay = TimeSpan.FromSeconds(1); }));

builder.Services.AddSeedFiles();
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddExceptionHandler<CustomExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks().AddNpgSql(postgres);

var app = builder.Build();
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<OnboardingContext>();
    await db.MigrateWithRetryAsync();
    await OnboardingSeeder.SeedAsync(db, scope.ServiceProvider.GetRequiredService<SeedFiles>()); // empty templates <- seed/reference
}

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapOnboardingEndpoints();
app.MapHealthChecks("/health").AllowAnonymous();
app.Run();
