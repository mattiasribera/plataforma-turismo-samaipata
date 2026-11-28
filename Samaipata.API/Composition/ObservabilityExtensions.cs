using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

namespace Samaipata.API.Composition;

/// <summary>OpenTelemetry metrics exported for Prometheus.</summary>
public static class ObservabilityExtensions
{
    /// <summary>Registers OpenTelemetry metrics (ASP.NET Core, HttpClient, runtime, custom meter) with the Prometheus exporter.</summary>
    public static WebApplicationBuilder AddSamaipataObservability(this WebApplicationBuilder builder)
    {
        // ── OpenTelemetry Metrics for Prometheus ───────────────────
        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService("samaipata-api", serviceVersion: "1.0.0")
                .AddAttributes(new Dictionary<string, object>
                {
                    ["deployment.environment"] = builder.Environment.EnvironmentName,
                }))
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddMeter("Samaipata")  // Custom metrics
                    .AddPrometheusExporter();
            });

        return builder;
    }
}
