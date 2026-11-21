using Carter;
using Leave.Api.Data;
using Leave.Api.Features.ApproveLeave;
using Leave.Api.Features.CancelLeave;
using Leave.Api.Features.GetLeaveById;
using Leave.Api.Features.GetLeaveHistory;
using Leave.Api.Features.RejectLeave;
using Leave.Api.Features.RequestLeave;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Database
var connectionString = builder.Configuration.GetConnectionString("LeaveDb");
builder.Services.AddDbContext<LeaveDbContext>(options => options.UseSqlServer(connectionString));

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
