// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Azure.Monitor.OpenTelemetry.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.ServiceDiscovery;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Sporeo.ServiceDefaults.Telemetry;

namespace Microsoft.Extensions.Hosting;

// Adds common Aspire services: service discovery, resilience, health checks, and OpenTelemetry.
// This project should be referenced by each service project in your solution.
// To learn more about using this project, see https://aka.ms/aspire/service-defaults
public static class Extensions
{
    private const string HealthEndpointPath = "/health";
    private const string AlivenessEndpointPath = "/alive";
    private const string BusHealthEndpointPath = "/health/bus";

    // The tag AddBuildingBlocksEventBus gives the MassTransit bus check instead of "ready".
    private const string BusHealthCheckTag = "masstransit";

    // The name of both the activity source and the meter of MassTransit
    // (DiagnosticHeaders.DefaultListenerName and InstrumentationOptions.MeterName).
    private const string MassTransitTelemetryName = "MassTransit";

    public static TBuilder AddServiceDefaults<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        builder.ConfigureOpenTelemetry();

        builder.AddDefaultHealthChecks();

        builder.Services.AddServiceDiscovery();

        builder.Services.ConfigureHttpClientDefaults(http =>
        {
            // Turn on service discovery by default
            http.AddServiceDiscovery();
        });

        // Uncomment the following to restrict the allowed schemes for service discovery.
        // builder.Services.Configure<ServiceDiscoveryOptions>(options =>
        // {
        //     options.AllowedSchemes = ["https"];
        // });

        return builder;
    }

    public static TBuilder ConfigureOpenTelemetry<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
        });

        builder.Services.AddOpenTelemetry()
            .WithMetrics(metrics =>
            {
                metrics.AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation()
                    .AddMeter("Sporeo.Fixtures.Worker")
                    .AddMeter("Sporeo.Fixtures.Integration")
                    .AddMeter(MassTransitTelemetryName);
            })
            .WithTracing(tracing =>
            {
                tracing.AddSource(builder.Environment.ApplicationName)
                    .AddSource(MassTransitTelemetryName)
                    .AddAspNetCoreInstrumentation(tracing =>
                        // Exclude health check requests from tracing
                        tracing.Filter = context =>
                            !context.Request.Path.StartsWithSegments(HealthEndpointPath)
                            && !context.Request.Path.StartsWithSegments(AlivenessEndpointPath)
                    )
                    // Uncomment the following line to enable gRPC instrumentation (requires the OpenTelemetry.Instrumentation.GrpcNetClient package)
                    //.AddGrpcClientInstrumentation()
                    .AddHttpClientInstrumentation(options =>
                    {
                        // Exclude the probes a service sends to the health endpoints of others, such as the active
                        // health checks of the gateway: the probed side does not trace them either.
                        options.FilterHttpRequestMessage = static request =>
                            request.RequestUri is not { } uri || !IsHealthEndpoint(uri.AbsolutePath);

                        options.EnrichWithHttpRequestMessage = static (activity, request) =>
                        {
                            if (request.RequestUri is null)
                                return;

                            var redacted = SensitiveUrlRedactor.Redact(request.RequestUri.ToString());
                            activity.SetTag("url.full", redacted);
                            activity.SetTag("http.url", redacted);
                        };
                    })
                    .AddProcessor(new SensitiveHttpUrlRedactingProcessor());
            });

        builder.AddOpenTelemetryExporters();

        return builder;
    }

    private static bool IsHealthEndpoint(string path) =>
        path is HealthEndpointPath or AlivenessEndpointPath;

    private static TBuilder AddOpenTelemetryExporters<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        var useOtlpExporter = !string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);

        if (useOtlpExporter)
        {
            builder.Services.AddOpenTelemetry().UseOtlpExporter();
        }

        if (!string.IsNullOrEmpty(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
        {
            builder.Services.AddOpenTelemetry()
                .UseAzureMonitor();
        }

        return builder;
    }

    public static TBuilder AddDefaultHealthChecks<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        builder.Services.AddHealthChecks()
            // Add a default liveness check to ensure app is responsive
            .AddCheck("self", () => HealthCheckResult.Healthy(), ["live"]);

        return builder;
    }

    public static WebApplication MapDefaultEndpoints(this WebApplication app)
    {
        // Liveness is always exposed; readiness (/health) includes dependency checks.
        // See https://aka.ms/aspire/healthchecks for securing these endpoints in production.
        app.MapHealthChecks(AlivenessEndpointPath, new HealthCheckOptions
        {
            Predicate = r => r.Tags.Contains("live")
        });

        app.MapHealthChecks(HealthEndpointPath, new HealthCheckOptions
        {
            Predicate = r => r.Tags.Contains("ready")
        });

        // The message bus, outside readiness: a broker outage must not take a service out of rotation,
        // but monitoring still has to see it. A service without a bus has no such check and reports healthy.
        app.MapHealthChecks(BusHealthEndpointPath, new HealthCheckOptions
        {
            Predicate = r => r.Tags.Contains(BusHealthCheckTag)
        });

        return app;
    }
}
