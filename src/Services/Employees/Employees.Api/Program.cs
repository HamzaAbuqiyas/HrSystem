using Employees.Infrastructure;
using Employees.Application;
using Employees.Api.Exceptions;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddOpenApi();

builder.Services.AddApplication();

builder.Services.AddExceptionHandler<ValidationExceptionHandler>(); // the catcher: ValidationException -> 400
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler(); // first, so it catches errors from everything after it

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
