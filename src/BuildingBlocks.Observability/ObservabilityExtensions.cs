using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace BuildingBlocks.Observability;

public static class ObservabilityExtensions
{
    // One line per service: builder.AddObservability("employees-api");
    //
    // OpenTelemetry collects 3 kinds of signals and sends them (OTLP) to the .NET Aspire dashboard:
    //   TRACES  = the journey of ONE request across services (gateway -> leave -> gRPC -> RabbitMQ -> worker)
    //   METRICS = numbers over time (requests/second, response times, memory)
    //   LOGS    = our ILogger messages, STRUCTURED (the {Placeholders} stay searchable fields)
    public static IHostApplicationBuilder AddObservability(this IHostApplicationBuilder builder, string serviceName)
    {
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
        });

        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName))
            .WithTracing(tracing => tracing
                // .NET itself already creates these activities; we only "subscribe" to them:
                .AddSource("Microsoft.AspNetCore")   // incoming HTTP requests (and gRPC calls)
                .AddSource("System.Net.Http")        // outgoing HTTP calls (Refit, gRPC client, YARP)
                .AddSource("MassTransit")            // publish / consume RabbitMQ messages
                .AddSource("Npgsql")                 // PostgreSQL commands (Marten, Attendance)
                .AddSource("Yarp.ReverseProxy")      // the gateway forwarding
                // SQL Server commands (Employees, Identity). Only inside a request or a message:
                // the Outbox polls the database every second, and those polls would flood the dashboard.
                .AddSqlClientInstrumentation(options => options.Filter = _ => Activity.Current is not null))
            .WithMetrics(metrics => metrics
                .AddMeter("Microsoft.AspNetCore.Hosting")
                .AddMeter("Microsoft.AspNetCore.Server.Kestrel")
                .AddMeter("System.Net.Http")
                .AddMeter("System.Runtime")
                .AddMeter("MassTransit"));

        // Send everything to the OTLP endpoint (the Aspire dashboard) only when one is configured:
        // OTEL_EXPORTER_OTLP_ENDPOINT=http://aspire-dashboard:18889 (set in docker-compose).
        if (!string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
            builder.Services.AddOpenTelemetry().UseOtlpExporter();

        return builder;
    }
}
