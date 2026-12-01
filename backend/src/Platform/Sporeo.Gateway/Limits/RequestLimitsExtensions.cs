// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Options;
using Sporeo.Gateway.Errors;

namespace Sporeo.Gateway.Limits;

/// <summary>
/// The request timeout and the body size limit of the gateway.
/// </summary>
internal static class RequestLimitsExtensions
{
    /// <summary>
    /// Applies the validated <see cref="RequestLimitsOptions"/> to the server and to the request timeouts.
    /// </summary>
    public static IServiceCollection AddRequestLimits(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RequestLimitsOptions>()
            .Bind(configuration.GetSection(RequestLimitsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        // Kestrel serves a container; App Service on Windows hosts the gateway in IIS, which ignores Kestrel's limits.
        services.AddOptions<KestrelServerOptions>().Configure<IOptions<RequestLimitsOptions>>((server, limits) =>
            server.Limits.MaxRequestBodySize = limits.Value.MaxRequestBodySize);
        services.AddOptions<IISServerOptions>().Configure<IOptions<RequestLimitsOptions>>((server, limits) =>
            server.MaxRequestBodySize = limits.Value.MaxRequestBodySize);

        services.AddRequestTimeouts();
        // Applies to every endpoint; a route with its own Timeout in the ReverseProxy section overrides it.
        services.AddOptions<RequestTimeoutOptions>().Configure<IOptions<RequestLimitsOptions>>((timeouts, limits) =>
            timeouts.DefaultPolicy = new RequestTimeoutPolicy
            {
                Timeout = limits.Value.RequestTimeout,
                TimeoutStatusCode = StatusCodes.Status504GatewayTimeout,
                WriteTimeoutResponse = WriteTimeoutResponseAsync
            });

        return services;
    }

    /// <summary>
    /// Rejects a body declared larger than the limit before anything is forwarded, then starts the request timeout.
    /// A chunked body without a declared length is cut off by the server once it passes the limit.
    /// </summary>
    public static WebApplication UseRequestLimits(this WebApplication app)
    {
        var limits = app.Services.GetRequiredService<IOptions<RequestLimitsOptions>>().Value;

        app.Use((context, next) => context.Request.ContentLength > limits.MaxRequestBodySize
            ? GatewayProblems.WriteAsync(context, StatusCodes.Status413PayloadTooLarge)
            : next(context));

        app.UseRequestTimeouts();

        return app;
    }

    // Inside the proxy pipeline the forwarder reports a timeout itself; this one came before it.
    private static Task WriteTimeoutResponseAsync(HttpContext context)
    {
        context.RequestServices.GetRequiredService<ILoggerFactory>()
            .CreateLogger(GatewayLog.TimeoutsCategory)
            .LogRequestTimedOutBeforeProxy(context.Request.Method, context.Request.Path);

        return GatewayProblems.WriteAsync(context, StatusCodes.Status504GatewayTimeout);
    }
}
