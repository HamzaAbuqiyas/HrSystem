using BuildingBlocks.Observability;
using LeavePolicy.Grpc.Data;
using LeavePolicy.Grpc.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// OpenTelemetry: traces, metrics and logs -> the .NET Aspire dashboard.
builder.AddObservability("leavepolicy-grpc");

builder.Services.AddGrpc();

// SQLite: a database in ONE file. Enough for a small table of rules.
builder.Services.AddDbContext<LeavePolicyContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("LeavePolicyDb")));

builder.Services.AddHealthChecks().AddDbContextCheck<LeavePolicyContext>();

var app = builder.Build();

// The SQLite file belongs only to this service, so it always creates/updates its tables on startup.
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<LeavePolicyContext>().Database.MigrateAsync();
}

app.MapGrpcService<LeavePolicyService>();
app.MapHealthChecks("/health");
app.MapGet("/", () => "LeavePolicy is a gRPC service. Use a gRPC client (the Leave service calls it).");

app.Run();
