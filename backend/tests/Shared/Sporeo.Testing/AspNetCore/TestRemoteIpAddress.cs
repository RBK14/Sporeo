// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Sporeo.Testing.AspNetCore;

/// <summary>
/// Sets the address of the direct sender of a test request, which the in-memory test server leaves empty.
/// The request names it in <see cref="HeaderName"/>; the middleware runs before the pipeline of the application,
/// so it plays the part of a trusted proxy or of a client that connects directly.
/// </summary>
public static class TestRemoteIpAddress
{
    /// <summary>
    /// The request header with the address of the sender, e.g. <c>10.0.0.4</c>.
    /// </summary>
    public const string HeaderName = "X-Test-Remote-Ip";

    /// <summary>
    /// Registers the middleware that reads <see cref="HeaderName"/> in front of the application.
    /// </summary>
    /// <param name="services">The service collection of the test host.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    public static IServiceCollection AddTestRemoteIpAddress(this IServiceCollection services) =>
        services.AddSingleton<IStartupFilter, StartupFilter>();

    /// <summary>
    /// Sends the request as if it came from <paramref name="address"/>.
    /// </summary>
    /// <param name="request">The request to send.</param>
    /// <param name="address">The address of the direct sender.</param>
    /// <returns>The same <paramref name="request"/> instance for chaining.</returns>
    public static HttpRequestMessage From(this HttpRequestMessage request, string address)
    {
        request.Headers.Add(HeaderName, address);
        return request;
    }

    private sealed class StartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, nextMiddleware) =>
            {
                if (context.Request.Headers.Remove(HeaderName, out var address))
                {
                    context.Connection.RemoteIpAddress = IPAddress.Parse(address.ToString());
                }

                return nextMiddleware(context);
            });

            next(app);
        };
    }
}
