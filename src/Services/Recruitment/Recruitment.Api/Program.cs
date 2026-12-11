using BuildingBlocks.Http;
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
using Recruitment.Api.Clients;
using Recruitment.Api.Data;
using Recruitment.Api.Endpoints;
using Refit;

var builder = WebApplication.CreateBuilder(args);
builder.AddObservability("recruitment-api");

var postgres = builder.Configuration.GetConnectionString("RecruitmentDb")!;
builder.Services.AddDbContext<RecruitmentContext>(o => o.UseNpgsql(postgres));
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<ForwardTokenHandler>();
builder.Services.AddRefitClient<IEmployeesApi>()
    .ConfigureHttpClient(c => c.BaseAddress = new Uri(builder.Configuration["ApiSettings:EmployeesUrl"]!))
    .AddHttpMessageHandler<ForwardTokenHandler>()
    .AddStandardResilienceHandler();

builder.Services.AddMessageBroker(builder.Configuration, configure: bus =>
    bus.AddEntityFrameworkOutbox<RecruitmentContext>(o => { o.UsePostgres(); o.UseBusOutbox(); o.QueryDelay = TimeSpan.FromSeconds(1); }));

builder.Services.AddSeedFiles();
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddExceptionHandler<CustomExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks().AddNpgSql(postgres);

var app = builder.Build();
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<RecruitmentContext>();
    await db.MigrateWithRetryAsync();
    await db.SeedReferenceDataAsync(scope.ServiceProvider.GetRequiredService<SeedFiles>(), "recruitment.json"); // empty lists <- seed/reference
}

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapRecruitmentEndpoints();
app.MapReferenceData<RecruitmentContext>("/api/recruitment", "EmploymentType"); // admin Settings
app.MapHealthChecks("/health").AllowAnonymous();
app.Run();
