using System.Text.Json.Serialization;
using BuildingBlocks.Auth;
using BuildingBlocks.Exceptions.Handler;
using BuildingBlocks.Messaging.MassTransit;
using BuildingBlocks.Observability;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Expenses.Api.Data;
using Expenses.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);
builder.AddObservability("expenses-api");

var postgres = builder.Configuration.GetConnectionString("ExpensesDb")!;
builder.Services.AddDbContext<ExpensesContext>(o => o.UseNpgsql(postgres));
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));


builder.Services.AddMessageBroker(builder.Configuration, typeof(Program).Assembly, configure: bus =>
    bus.AddEntityFrameworkOutbox<ExpensesContext>(o => { o.UsePostgres(); o.UseBusOutbox(); o.QueryDelay = TimeSpan.FromSeconds(1); }));

builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddExceptionHandler<CustomExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks().AddNpgSql(postgres);

var app = builder.Build();
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<ExpensesContext>().Database.MigrateAsync();
}

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapExpenseEndpoints();
app.MapHealthChecks("/health").AllowAnonymous();
app.Run();
