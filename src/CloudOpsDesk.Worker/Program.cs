using CloudOpsDesk.Infrastructure;
using CloudOpsDesk.Worker;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddCloudOpsDesk(builder.Configuration);
builder.Services.AddHostedService<Worker>();

builder.Services
    .AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("CloudOpsDesk.Worker"))
    .WithTracing(tracing =>
    {
        tracing
            .AddHttpClientInstrumentation()
            .AddOtlpExporter();
    })
    .WithMetrics(metrics =>
    {
        metrics
            .AddHttpClientInstrumentation()
            .AddRuntimeInstrumentation()
            .AddOtlpExporter();
    });

var host = builder.Build();
host.Run();
