using BuildingBlocks.Observability;
using BuildingBlocks.Exceptions.Handler;
using Employees.Api.Exceptions;
using Employees.Application;
using Employees.Infrastructure;
using BuildingBlocks.Auth;
using BuildingBlocks.ReferenceData;
using Employees.Infrastructure.Data;
using BuildingBlocks.Messaging.MassTransit;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// OpenTelemetry: traces, metrics and logs -> the .NET Aspire dashboard.
builder.AddObservability("employees-api");

builder.Services.AddControllers()
    // Bad JSON (e.g. "not-a-guid") -> a generic message, without our internal class names.
    .AddJsonOptions(options => options.AllowInputFormatterExceptionMessages = false)
    .ConfigureApiBehaviorOptions(options =>
    {
        // When ASP.NET itself rejects a body (missing field, bad Guid...), answer with the SAME shape
        // as our FluentValidation errors, so the client always sees one error format.
        options.InvalidModelStateResponseFactory = context =>
            new BadRequestObjectResult(new ValidationProblemDetails(context.ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation failed",
                Instance = context.HttpContext.Request.Path,
                Extensions = { ["traceId"] = context.HttpContext.TraceIdentifier }
            })
            { ContentTypes = { "application/problem+json" } };
    });

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddMemoryCache(); // small, short-lived answers that are the same for everybody (celebrations)

// RabbitMQ through MassTransit + the EF Core Outbox (events are saved with the data, then sent).
builder.Services.AddMessageBroker(builder.Configuration, configure: bus => bus.AddEmployeesOutbox());

// JWT from the Identity service: who are you (authentication) + what can you do (authorization).
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddOpenApi();

// The catchers, tried IN THIS ORDER:
builder.Services.AddExceptionHandler<DomainExceptionHandler>();  // 1. Employees only: broken domain rule -> 400
builder.Services.AddExceptionHandler<CustomExceptionHandler>();  // 2. global (BuildingBlocks): validation 400, not found 404, rest 500
builder.Services.AddProblemDetails();

var app = builder.Build();

// Docker turns this on (Database__MigrateOnStartup=true): the container's database starts empty.
// Running from Visual Studio, it stays off, so your local database is never changed by surprise.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await app.Services.MigrateDatabaseAsync();
}

app.UseExceptionHandler(); // first, so it catches errors from everything after it

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseHttpsRedirection();

app.UseAuthentication(); // 1. read the token -> who is the user?
app.UseAuthorization();  // 2. check the rules -> are they allowed?

app.MapControllers();
app.MapReferenceData<ApplicationDbContext>("/api/employees", "DocumentCategory"); // admin Settings

app.MapHealthChecks("/health").AllowAnonymous(); // "Healthy" when the API is up AND the database answers

app.Run();

// Lets the integration tests (WebApplicationFactory<Program>) start this API in memory.
public partial class Program;
