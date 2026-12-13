using AppointMe.Api.HealthChecks;
using Azure.Monitor.OpenTelemetry.Exporter;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace AppointMe.Api.OpenTelemetry;

internal static class OpenTelemetryExtensions
{
    private const string ServiceNameKey = "OTEL_SERVICE_NAME";
    private const string TraceSamplingRatioKey = "Telemetry:TraceSamplingRatio";
    private const string OtlpEndpointKey = "OTEL_EXPORTER_OTLP_ENDPOINT";
    private const string AzureMonitorConnectionStringKey = "APPLICATIONINSIGHTS_CONNECTION_STRING";

    extension(IServiceCollection services)
    {
        public IServiceCollection AddAppointMeOpenTelemetry(IConfiguration configuration)
        {
            var openTelemetry = services
                .AddOpenTelemetry()
                .ConfigureResource(resource =>
                {
                    if (string.IsNullOrWhiteSpace(configuration[ServiceNameKey]))
                    {
                        resource.AddService(serviceName: "AppointMe.Api", serviceVersion: "1.0.0");
                    }
                })
                .WithTracing(tracing =>
                {
                    tracing
                        .AddAspNetCoreInstrumentation(options =>
                            options.Filter = context => !HealthCheckExtensions.IsHealthCheckPath(context.Request.Path))
                        .AddHttpClientInstrumentation()
                        .AddSqlClientInstrumentation(options => { options.RecordException = true; })
                        .AddSource("Wolverine");
                })
                .WithMetrics(metrics =>
                {
                    metrics
                        .AddAspNetCoreInstrumentation()
                        .AddHttpClientInstrumentation()
                        .AddMeter("Wolverine*");
                })
                .WithLogging(
                    configureBuilder: null,
                    configureOptions: options =>
                    {
                        options.IncludeFormattedMessage = true;
                        options.IncludeScopes = true;
                    });

            if (!string.IsNullOrWhiteSpace(configuration[OtlpEndpointKey]))
            {
                openTelemetry.UseOtlpExporter();
            }

            var azureMonitorConnectionString = configuration[AzureMonitorConnectionStringKey];
            if (!string.IsNullOrWhiteSpace(azureMonitorConnectionString))
            {
                openTelemetry.UseAzureMonitorExporter(options =>
                {
                    options.ConnectionString = azureMonitorConnectionString;
                    options.EnableTraceBasedLogsSampler = false;

                    // A fixed share of traces instead of the exporter's default limit of five a second,
                    // which lets all of the background polling through on a quiet system.
                    var traceSamplingRatio = configuration.GetValue<float?>(TraceSamplingRatioKey);
                    if (traceSamplingRatio is not null)
                    {
                        options.SamplingRatio = traceSamplingRatio.Value;
                        options.TracesPerSecond = null;
                    }
                });
            }

            return services;
        }
    }
}
