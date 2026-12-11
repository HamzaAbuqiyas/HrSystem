using BuildingBlocks.Data;
using BuildingBlocks.Observability;
using Attendance.Api.Data;
using Attendance.Api.Endpoints;
using Attendance.Api.Repositories;
using BuildingBlocks.Auth;
using BuildingBlocks.Exceptions.Handler;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// OpenTelemetry: traces, metrics and logs -> the .NET Aspire dashboard.
builder.AddObservability("attendance-api");

var postgres = builder.Configuration.GetConnectionString("AttendanceDb")!;
var redis = builder.Configuration.GetConnectionString("Redis")!;

builder.Services.AddDbContext<AttendanceContext>(options => options.UseNpgsql(postgres));

// Redis as the distributed cache (shared by every instance of this API).
builder.Services.AddStackExchangeRedisCache(options => options.Configuration = redis);

// Decorator pattern with Scrutor:
// 1. register the real repository   2. wrap it with the cached one.
// Whoever asks for IAttendanceRepository gets: CachedAttendanceRepository -> AttendanceRepository.
builder.Services.AddScoped<IAttendanceRepository, AttendanceRepository>();
builder.Services.Decorate<IAttendanceRepository, CachedAttendanceRepository>();

builder.Services.AddSingleton(TimeProvider.System); // "now", replaceable in tests

// JWT from the Identity service: every endpoint needs a logged-in user.
builder.Services.AddJwtAuthentication(builder.Configuration);

builder.Services.AddExceptionHandler<CustomExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

builder.Services.AddHealthChecks()
    .AddNpgSql(postgres)
    .AddRedis(redis);

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AttendanceContext>().MigrateWithRetryAsync();
}

app.UseExceptionHandler();

app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.MapAttendanceEndpoints();
app.MapHealthChecks("/health").AllowAnonymous();

app.Run();
