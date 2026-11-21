using Carter;
using Leave.Api.Features.ApproveLeave;
using Leave.Api.Features.CancelLeave;
using Leave.Api.Features.GetLeaveById;
using Leave.Api.Features.GetLeaveHistory;
using Leave.Api.Features.RejectLeave;
using Leave.Api.Features.RequestLeave;
using Marten;
using Weasel.Core;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Database - Marten: stores C# objects as JSON documents in PostgreSQL.
// "LeavePostgres" comes from User Secrets (the password is never in the code or in git).
builder.Services.AddMarten(options =>
{
    options.Connection(builder.Configuration.GetConnectionString("LeavePostgres")!);
    options.UseSystemTextJsonForSerialization(enumStorage: EnumStorage.AsString); // "Pending", not 0
})
.UseLightweightSessions();

// Handlers (one per feature)
builder.Services.AddScoped<RequestLeaveHandler>();
builder.Services.AddScoped<GetLeaveHistoryHandler>();
builder.Services.AddScoped<GetLeaveByIdHandler>();
builder.Services.AddScoped<ApproveLeaveHandler>();
builder.Services.AddScoped<RejectLeaveHandler>();
builder.Services.AddScoped<CancelLeaveHandler>();

builder.Services.AddOpenApi();

// Carter: finds every ICarterModule (the endpoints)
builder.Services.AddCarter();

// Minimal APIs: enums as text in JSON ("Annual", not 0)
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Minimal APIs: check [Required] / [MaxLength] on the forms (controllers did this automatically)
builder.Services.AddValidation();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// No UseAuthorization() yet: login/roles come in Phase 10 (Identity).
// AddControllers() used to register its services for us - without it, UseAuthorization() crashes at startup.

app.MapCarter();

app.Run();
