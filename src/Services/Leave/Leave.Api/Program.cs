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

// Add services to the container.

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter())); // enums as text in JSON: "Annual", not 0
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi

var connectionString = builder.Configuration.GetConnectionString("LeaveDb");
builder.Services.AddDbContext<LeaveDbContext>(options => options.UseSqlServer(connectionString));

builder.Services.AddScoped<RequestLeaveHandler>();
builder.Services.AddScoped<GetLeaveHistoryHandler>();
builder.Services.AddScoped<ApproveLeaveHandler>();
builder.Services.AddScoped<RejectLeaveHandler>();
builder.Services.AddScoped<CancelLeaveHandler>();
builder.Services.AddScoped<GetLeaveByIdHandler>();
builder.Services.AddOpenApi();



builder.Services.AddCarter();

// Minimal APIs: enums as text in JSON ("Annual", not 0)
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Minimal APIs: check [Required] / [MaxLength] on the forms (controllers did this automatically)
builder.Services.AddValidation();
var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();
app.MapCarter();
app.Run();
