// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Timeouts;
using Sporeo.Gateway.Errors;
using Yarp.ReverseProxy.Forwarder;

namespace Sporeo.Gateway.Proxy;

/// <summary>
/// The steps the gateway adds to the YARP proxy pipeline.
/// </summary>
internal static class ProxyPipelineExtensions
{
    /// <summary>
    /// Lets the responses of the services pass through as they are, empty error responses included, so the status
    /// code pages only ever describe the gateway's own errors. Over HTTP/1.1 the Content-Length: 0 of an empty response
    /// already keeps them away, but over HTTP/2 (negotiated over TLS) an empty response may come without that header.
    /// </summary>
    public static IReverseProxyApplicationBuilder UseServiceResponsesAsIs(this IReverseProxyApplicationBuilder proxy)
    {
        proxy.Use((context, next) =>
        {
            if (context.Features.Get<IStatusCodePagesFeature>() is { } statusCodePages)
            {
                statusCodePages.Enabled = false;
            }

            return next(context);
        });

        return proxy;
    }

    /// <summary>
    /// Describes a request the gateway could not forward with ProblemDetails: 502 when the service cannot be
    /// reached, 504 when it answers too late, or the status YARP chose for a broken client request. YARP sets only
    /// the status, and the status code pages are off for proxied requests. YARP logs the other errors; a timeout,
    /// which it takes for a cancelled request, is logged here.
    /// </summary>
    public static IReverseProxyApplicationBuilder UseForwarderErrorProblemDetails(
        this IReverseProxyApplicationBuilder proxy)
    {
        var timeouts = proxy.ApplicationServices.GetRequiredService<ILoggerFactory>()
            .CreateLogger(GatewayLog.TimeoutsCategory);

        proxy.Use(async (context, next) =>
        {
            await next(context);

            if (context.GetForwarderErrorFeature() is null || context.Response.HasStarted)
            {
                return;
            }

            // The request timeout cancels the request the way a disconnected client does, so YARP cannot tell
            // the two apart; the timeout's own token can.
            var timedOut = context.Features.Get<IHttpRequestTimeoutFeature>()?.RequestTimeoutToken
                .IsCancellationRequested == true;

            if (timedOut)
            {
                var proxyFeature = context.GetReverseProxyFeature();
                timeouts.LogServiceTimedOut(
                    proxyFeature.Route.Config.RouteId,
                    context.Request.Method,
                    context.Request.Path,
                    proxyFeature.ProxiedDestination?.Model.Config.Address);
            }

            await GatewayProblems.WriteAsync(
                context,
                timedOut ? StatusCodes.Status504GatewayTimeout : context.Response.StatusCode);
        });

        return proxy;
    }
}
