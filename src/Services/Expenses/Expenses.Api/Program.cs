using BuildingBlocks.Data;
using System.Text.Json.Serialization;
using BuildingBlocks.Auth;
using BuildingBlocks.Exceptions.Handler;
using BuildingBlocks.Messaging.MassTransit;
using BuildingBlocks.Http;
using BuildingBlocks.Observability;
using BuildingBlocks.ReferenceData;
using BuildingBlocks.Seeding;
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

builder.Services.AddSeedFiles();
builder.Services.AddEmployeeDirectory(builder.Configuration); // "who is in my team?" -> Employees API
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddExceptionHandler<CustomExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks().AddNpgSql(postgres);

var app = builder.Build();
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ExpensesContext>();
    await db.MigrateWithRetryAsync();
    await db.SeedReferenceDataAsync(scope.ServiceProvider.GetRequiredService<SeedFiles>(), "expenses.json"); // empty lists <- seed/reference
}

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.MapExpenseEndpoints();
app.MapReferenceData<ExpensesContext>("/api/expenses", ExpenseEndpoints.CategoryList); // admin Settings
app.MapHealthChecks("/health").AllowAnonymous();
app.Run();
