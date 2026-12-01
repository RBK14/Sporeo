// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OpenTelemetry;
using OpenTelemetry.Context.Propagation;

namespace Sporeo.Gateway.Observability;

/// <summary>
/// The correlation id of a request is the id of its trace, which starts in the gateway
/// (<see cref="UntrustedTraceContextPropagator"/>) and reaches the service in <c>traceparent</c>. The gateway returns
/// it in <see cref="HeaderName"/>, so a client can quote it and the trace can be found in the telemetry.
/// </summary>
internal static partial class CorrelationIdExtensions
{
    /// <summary>
    /// The response header with the correlation id.
    /// </summary>
    public const string HeaderName = "X-Correlation-ID";

    /// <summary>
    /// The tag of the gateway's span with the correlation id a client sent of its own.
    /// </summary>
    public const string ClientCorrelationIdTag = "sporeo.client_correlation_id";

    /// <summary>
    /// Replaces the propagator ASP.NET Core reads the incoming trace context with, so every trace starts here.
    /// </summary>
    public static IServiceCollection AddCorrelationId(this IServiceCollection services)
    {
        // For the whole process: the ASP.NET Core instrumentation of OpenTelemetry extracts the incoming context once
        // more with its own default propagator, trace context and baggage, and starts a child of the client's trace
        // when it differs. It leaves the extraction to ASP.NET Core, whose propagator is replaced below, only for the
        // plain trace context propagator. The gateway sends no baggage, and the HTTP clients inject the context with
        // DistributedContextPropagator.Current, not with this one.
        Sdk.SetDefaultTextMapPropagator(new TraceContextPropagator());

        services.Replace(ServiceDescriptor.Singleton<DistributedContextPropagator>(
            new UntrustedTraceContextPropagator(DistributedContextPropagator.Current)));

        return services;
    }

    /// <summary>
    /// Returns the correlation id on every response, the gateway's own errors included. An id the client sent of its
    /// own is kept, when well-formed, on the gateway's span and in the scope of its logs only: it replaces nothing and
    /// is not forwarded.
    /// </summary>
    /// <remarks>
    /// Runs before the exception handler: the header is set when the response starts, after the handler has cleared
    /// the headers of a failed request.
    /// </remarks>
    public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder app)
    {
        var logger = app.ApplicationServices.GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(CorrelationIdExtensions).FullName!);

        return app.Use(async (context, next) =>
        {
            var activity = context.Features.Get<IHttpActivityFeature>()?.Activity;
            var correlationId = activity?.TraceId.ToHexString() ?? context.TraceIdentifier;

            context.Response.OnStarting(() =>
            {
                context.Response.Headers[HeaderName] = correlationId;
                return Task.CompletedTask;
            });

            var clientCorrelationId = context.Request.Headers[HeaderName].ToString();
            context.Request.Headers.Remove(HeaderName);

            if (!ClientCorrelationId().IsMatch(clientCorrelationId))
            {
                await next(context);
                return;
            }

            activity?.SetTag(ClientCorrelationIdTag, clientCorrelationId);

            using (logger.BeginScope(new Dictionary<string, object> { ["ClientCorrelationId"] = clientCorrelationId }))
            {
                await next(context);
            }
        });
    }

    // Short and free of characters that could forge a log line or a header.
    [GeneratedRegex("^[A-Za-z0-9._:-]{1,64}$")]
    private static partial Regex ClientCorrelationId();
}
