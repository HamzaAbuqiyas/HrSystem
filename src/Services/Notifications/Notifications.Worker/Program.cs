using BuildingBlocks.Observability;
using BuildingBlocks.Messaging.MassTransit;
using MassTransit;
using Notifications.Worker.Clients;
using Notifications.Worker.Idempotency;
using Notifications.Worker.Senders;
using Refit;
using StackExchange.Redis;

// A WORKER: no controllers, no endpoints. Nobody calls it.
// It just listens to RabbitMQ and reacts to events.
var builder = Host.CreateApplicationBuilder(args);

// OpenTelemetry: traces, metrics and logs -> the .NET Aspire dashboard.
builder.AddObservability("notifications-worker");

// Redis remembers which events were already handled (idempotent consumers).
builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(builder.Configuration.GetConnectionString("Redis")!));

// MassTransit finds every IConsumer<T> in this project and creates a queue for each one.
// The idempotency filter runs before every consumer.
builder.Services.AddMessageBroker(builder.Configuration, typeof(Program).Assembly,
    configureBus: (context, rabbit) => rabbit.UseConsumeFilter(typeof(IdempotentConsumeFilter<>), context));

// Refit client for Identity: used to log in as the "notifications" service account.
// AddStandardResilienceHandler = Polly: timeout, retry with backoff, circuit breaker.
builder.Services.AddRefitClient<IIdentityApi>()
    .ConfigureHttpClient(client => client.BaseAddress = new Uri(builder.Configuration["ApiSettings:IdentityUrl"]!))
    .AddStandardResilienceHandler();

// Refit + HttpClientFactory: a typed client for the Employees REST API.
// ServiceTokenHandler adds the JWT to every request (Employees needs a logged-in caller).
builder.Services.AddTransient<ServiceTokenHandler>();
builder.Services.AddRefitClient<IEmployeesApi>()
    .ConfigureHttpClient(client => client.BaseAddress = new Uri(builder.Configuration["ApiSettings:EmployeesUrl"]!))
    .AddHttpMessageHandler<ServiceTokenHandler>()
    .AddStandardResilienceHandler();

// Email: "Log" = write to the log (default), "Smtp" = really send with MailKit (Docker uses Mailpit).
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));
if (builder.Configuration["Email:Provider"] == "Smtp")
    builder.Services.AddSingleton<INotificationSender, SmtpNotificationSender>();
else
    builder.Services.AddSingleton<INotificationSender, LogNotificationSender>();

var host = builder.Build();
host.Run();
