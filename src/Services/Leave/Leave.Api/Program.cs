using BuildingBlocks.Seeding;
using BuildingBlocks.Http;
using BuildingBlocks.Observability;
using BuildingBlocks.Auth;
using BuildingBlocks.Exceptions.Handler;
using BuildingBlocks.Messaging.MassTransit;
using Carter;
using Leave.Api.Features.ApproveLeave;
using Leave.Api.Features.CancelLeave;
using Leave.Api.Features.GetLeaveById;
using Leave.Api.Features.GetLeaveHistory;
using Leave.Api.Features.GetLeaveBalance;
using Leave.Api.Features.GetLeaveCalendar;
using Leave.Api.Common;
using Leave.Api.Features.RejectLeave;
using Leave.Api.Features.RequestLeave;
using Marten;
using Weasel.Core;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// OpenTelemetry: traces, metrics and logs -> the .NET Aspire dashboard.
builder.AddObservability("leave-api");

// Database - Marten: stores C# objects as JSON documents in PostgreSQL.
// "LeavePostgres" comes from User Secrets (the password is never in the code or in git).
var leaveConnectionString = builder.Configuration.GetConnectionString("LeavePostgres")!;

builder.Services.AddMarten(options =>
{
    options.Connection(leaveConnectionString);
    options.UseSystemTextJsonForSerialization(enumStorage: EnumStorage.AsString); // "Pending", not 0
    options.Schema.For<Leave.Api.Common.Outbox.OutboxMessage>().Index(m => m.SentAtUtc); // the publisher looks for unsent ones
})
.UseLightweightSessions();

// Handlers (one per feature)
builder.Services.AddHostedService<Leave.Api.Common.Outbox.OutboxPublisher>(); // sends the outbox to RabbitMQ
builder.Services.AddEmployeeDirectory(builder.Configuration);                   // "who is in my team?" -> Employees API
builder.Services.AddScoped<RequestLeaveHandler>();
builder.Services.AddScoped<GetLeaveHistoryHandler>();
builder.Services.AddScoped<GetLeaveByIdHandler>();
builder.Services.AddScoped<Leave.Api.Features.GetPendingLeaves.GetPendingLeavesHandler>();
builder.Services.AddScoped<ApproveLeaveHandler>();
builder.Services.AddScoped<RejectLeaveHandler>();
builder.Services.AddScoped<CancelLeaveHandler>();
builder.Services.AddScoped<GetLeaveBalanceHandler>();
builder.Services.AddScoped<GetLeaveCalendarHandler>();
builder.Services.AddScoped<Leave.Api.Features.GetLeaveStats.GetLeaveStatsHandler>();
builder.Services.AddScoped<Leave.Api.Features.GetPayrollSummary.GetPayrollSummaryHandler>();

// Working days (weekends + public holidays from LeavePolicy), cached in memory.
builder.Services.AddMemoryCache();
builder.Services.AddSeedFiles(); // seed/demo/leaves.json (demo leaves, only when Seed:Demo=true)
builder.Services.AddScoped<WorkCalendarService>();

// gRPC client for the LeavePolicy service (generated from leavepolicy.proto).
// The factory manages the connection, like AddHttpClient does for REST.
// Polly (standard resilience handler): timeout per try, RETRY with backoff on network errors,
// CIRCUIT BREAKER (stop calling a service that keeps failing, give it time to recover), total timeout.
builder.Services.AddGrpcClient<LeavePolicy.Grpc.LeavePolicyProtoService.LeavePolicyProtoServiceClient>(options =>
    options.Address = new Uri(builder.Configuration["GrpcSettings:LeavePolicyUrl"]!))
    .AddStandardResilienceHandler();

// RabbitMQ through MassTransit: the handlers publish integration events.
builder.Services.AddMessageBroker(builder.Configuration);

// JWT from the Identity service. Approve/reject need Manager or Admin.
builder.Services.AddJwtAuthentication(builder.Configuration);

builder.Services.AddOpenApi();

// Carter: finds every ICarterModule (the endpoints)
builder.Services.AddCarter();

// Minimal APIs: enums as text in JSON ("Annual", not 0)
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Minimal APIs: check [Required] / [MaxLength] on the forms (controllers did this automatically)
builder.Services.AddValidation();

// The global catcher (shared from BuildingBlocks): any unexpected error -> clean ProblemDetails
builder.Services.AddExceptionHandler<CustomExceptionHandler>();
builder.Services.AddProblemDetails();

// Health check: "can we reach PostgreSQL?" (shown at /health)
builder.Services.AddHealthChecks().AddNpgSql(leaveConnectionString);

var app = builder.Build();

await app.Services.SeedDemoLeavesAsync(); // demo leaves for the demo company (Seed:Demo=true, empty database only)

app.UseExceptionHandler(); // first, so it catches errors from everything after it

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapCarter();

app.MapHealthChecks("/health").AllowAnonymous();

app.Run();

// Lets the integration tests (WebApplicationFactory<Program>) start this API in memory.
public partial class Program;
