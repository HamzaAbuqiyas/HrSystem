using BuildingBlocks.Messaging.MassTransit;
using Notifications.Worker.Clients;
using Notifications.Worker.Senders;
using Refit;

// A WORKER: no controllers, no endpoints. Nobody calls it.
// It just listens to RabbitMQ and reacts to events.
var builder = Host.CreateApplicationBuilder(args);

// MassTransit finds every IConsumer<T> in this project and creates a queue for each one.
builder.Services.AddMessageBroker(builder.Configuration, typeof(Program).Assembly);

// Refit + HttpClientFactory: a typed client for the Employees REST API.
builder.Services.AddRefitClient<IEmployeesApi>()
    .ConfigureHttpClient(client => client.BaseAddress = new Uri(builder.Configuration["ApiSettings:EmployeesUrl"]!));

builder.Services.AddSingleton<INotificationSender, LogNotificationSender>();

var host = builder.Build();
host.Run();
