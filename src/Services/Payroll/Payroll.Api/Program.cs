using BuildingBlocks.Http;
using BuildingBlocks.Data;
using BuildingBlocks.Auth;
using BuildingBlocks.Exceptions.Handler;
using BuildingBlocks.Messaging.MassTransit;
using BuildingBlocks.Observability;
using BuildingBlocks.ReferenceData;
using BuildingBlocks.Seeding;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Payroll.Api.Calculation;
using Payroll.Api.Clients;
using Payroll.Api.Data;
using Payroll.Api.Endpoints;
using QuestPDF.Infrastructure;
using Refit;

var builder = WebApplication.CreateBuilder(args);

builder.AddObservability("payroll-api");

var postgres = builder.Configuration.GetConnectionString("PayrollDb")!;
builder.Services.AddDbContext<PayrollContext>(options => options.UseNpgsql(postgres));

// Tax / social security rates: from configuration.
builder.Services.AddScoped<RunPayrollService>();
builder.Services.AddSingleton(TimeProvider.System);

// Refit clients + Polly. ForwardTokenHandler passes the caller's JWT to Employees and Leave.
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<ForwardTokenHandler>();
builder.Services.AddRefitClient<IEmployeesApi>()
    .ConfigureHttpClient(c => c.BaseAddress = new Uri(builder.Configuration["ApiSettings:EmployeesUrl"]!))
    .AddHttpMessageHandler<ForwardTokenHandler>()
    .AddStandardResilienceHandler();
builder.Services.AddRefitClient<IExpensesApi>()
    .ConfigureHttpClient(c => c.BaseAddress = new Uri(builder.Configuration["ApiSettings:ExpensesUrl"]!))
    .AddHttpMessageHandler<ForwardTokenHandler>()
    .AddStandardResilienceHandler();
builder.Services.AddRefitClient<ILeaveApi>()
    .ConfigureHttpClient(c => c.BaseAddress = new Uri(builder.Configuration["ApiSettings:LeaveUrl"]!))
    .AddHttpMessageHandler<ForwardTokenHandler>()
    .AddStandardResilienceHandler();

// RabbitMQ + the EF Core outbox on PostgreSQL: PayslipIssued events are saved with the payslips.
builder.Services.AddMessageBroker(builder.Configuration, configure: bus =>
    bus.AddEntityFrameworkOutbox<PayrollContext>(outbox =>
    {
        outbox.UsePostgres();
        outbox.UseBusOutbox();
        outbox.QueryDelay = TimeSpan.FromSeconds(1);
    }));

// QuestPDF is free for small companies / open source ("Community" license).
QuestPDF.Settings.License = LicenseType.Community;

builder.Services.AddSeedFiles();
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddExceptionHandler<CustomExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks().AddNpgSql(postgres);

var app = builder.Build();

if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<PayrollContext>();
    await db.MigrateWithRetryAsync();
    await db.SeedReferenceDataAsync(scope.ServiceProvider.GetRequiredService<SeedFiles>(), "payroll.json"); // missing settings <- seed/reference
}

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();

app.MapPayrollEndpoints();
app.MapReferenceData<PayrollContext>("/api/payroll"); // admin Settings (no lists, only settings)
app.MapHealthChecks("/health").AllowAnonymous();

app.Run();

public partial class Program; // for WebApplicationFactory in tests
