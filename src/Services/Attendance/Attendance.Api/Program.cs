using Attendance.Api.Data;
using Attendance.Api.Endpoints;
using Attendance.Api.Repositories;
using BuildingBlocks.Exceptions.Handler;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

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
    await scope.ServiceProvider.GetRequiredService<AttendanceContext>().Database.MigrateAsync();
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapAttendanceEndpoints();
app.MapHealthChecks("/health");

app.Run();
