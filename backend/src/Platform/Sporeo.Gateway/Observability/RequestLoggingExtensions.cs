// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.HttpLogging;

namespace Sporeo.Gateway.Observability;

/// <summary>
/// One log line per request: the method, the path, the status and the duration. Never the query, the headers or the
/// body, which may carry tokens and personal data. The trace id, which is the correlation id, comes with the line from
/// the logging scope and the OpenTelemetry exporter.
/// </summary>
internal static class RequestLoggingExtensions
{
    /// <summary>
    /// Registers the request log with the fields above.
    /// </summary>
    public static IServiceCollection AddRequestLogging(this IServiceCollection services) =>
        services.AddHttpLogging(logging =>
        {
            logging.LoggingFields = HttpLoggingFields.RequestMethod
                | HttpLoggingFields.RequestPath
                | HttpLoggingFields.ResponseStatusCode
                | HttpLoggingFields.Duration;
            logging.CombineLogs = true;
        });

    /// <summary>
    /// Logs every request but the probes of the orchestrator, which would bury the others.
    /// </summary>
    public static IApplicationBuilder UseRequestLogging(this IApplicationBuilder app) =>
        app.UseWhen(
            context => !context.Request.Path.StartsWithSegments("/health")
                && !context.Request.Path.StartsWithSegments("/alive"),
            branch => branch.UseHttpLogging());
}
