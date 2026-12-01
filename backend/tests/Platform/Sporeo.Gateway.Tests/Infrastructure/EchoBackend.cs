// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Sporeo.Gateway.Tests.Infrastructure;

/// <summary>
/// A stand-in for one service behind the gateway: a real Kestrel server on a free loopback port, because YARP
/// forwards over sockets and cannot reach an in-memory test server. It records every request and answers with an
/// <see cref="EchoResponse"/>, or with the canned response that <see cref="RespondHeader"/> asks for, after the delay
/// that <see cref="DelayHeader"/> asks for. The probes of the gateway's active health checks are counted apart, in
/// <see cref="HealthProbes"/>, and answered as <see cref="Healthy"/> says.
/// </summary>
public sealed class EchoBackend : IAsyncDisposable
{
    /// <summary>
    /// The request header that asks for a canned response instead of the echo.
    /// </summary>
    public const string RespondHeader = "X-Test-Respond";

    /// <summary>
    /// The request header that delays the response by the given number of milliseconds.
    /// </summary>
    public const string DelayHeader = "X-Test-Delay-Ms";

    /// <summary>An empty 401, like the challenge of the Identity service.</summary>
    public const string EmptyUnauthorized = "empty-401";

    /// <summary>An OAuth error of the token endpoint.</summary>
    public const string OAuthError = "oauth-error";

    public const string OAuthErrorBody = """{"error":"invalid_grant","error_description":"The credentials are invalid."}""";

    private readonly WebApplication _app;
    private readonly ConcurrentQueue<EchoResponse> _requests = new();
    private int _healthProbes;

    private EchoBackend(string service, WebApplication app)
    {
        Service = service;
        _app = app;
    }

    /// <summary>
    /// Gets the name of the service the backend stands in for, e.g. <c>identity-api</c>.
    /// </summary>
    public string Service { get; }

    /// <summary>
    /// Gets the address the backend listens on.
    /// </summary>
    public string Address => _app.Urls.Single();

    /// <summary>
    /// Gets the requests the backend received.
    /// </summary>
    public IReadOnlyCollection<EchoResponse> Requests => _requests;

    /// <summary>
    /// Gets or sets whether the backend answers its health endpoint with 200 rather than 503.
    /// </summary>
    public bool Healthy { get; set; } = true;

    /// <summary>
    /// Gets or sets how long the backend takes to answer its health endpoint.
    /// </summary>
    public TimeSpan HealthDelay { get; set; } = TimeSpan.Zero;

    /// <summary>
    /// Gets the number of probes of the health endpoint the backend received.
    /// </summary>
    public int HealthProbes => Volatile.Read(ref _healthProbes);

    public static async Task<EchoBackend> StartAsync(string service)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();

        var app = builder.Build();
        var backend = new EchoBackend(service, app);
        app.Run(backend.HandleAsync);

        await app.StartAsync();

        return backend;
    }

    private async Task HandleAsync(HttpContext context)
    {
        if (context.Request.Path == "/health")
        {
            Interlocked.Increment(ref _healthProbes);
            await Task.Delay(HealthDelay, context.RequestAborted);
            context.Response.StatusCode = Healthy ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable;
            return;
        }

        using var reader = new StreamReader(context.Request.Body, Encoding.UTF8);
        var echo = new EchoResponse(
            Service,
            context.Request.Method,
            context.Request.Path.Value ?? string.Empty,
            context.Request.QueryString.Value ?? string.Empty,
            context.Request.Headers.ToDictionary(
                header => header.Key,
                header => header.Value.ToString(),
                StringComparer.OrdinalIgnoreCase),
            await reader.ReadToEndAsync(context.RequestAborted));

        _requests.Enqueue(echo);

        if (int.TryParse(context.Request.Headers[DelayHeader], out var delay))
        {
            await Task.Delay(delay, context.RequestAborted);
        }

        switch (context.Request.Headers[RespondHeader].ToString())
        {
            case EmptyUnauthorized:
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentLength = 0;
                return;

            case OAuthError:
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                context.Response.ContentType = "application/json;charset=UTF-8";
                await context.Response.WriteAsync(OAuthErrorBody, context.RequestAborted);
                return;

            default:
                await context.Response.WriteAsJsonAsync(echo, context.RequestAborted);
                return;
        }
    }

    public async ValueTask DisposeAsync() => await _app.DisposeAsync();
}

/// <summary>
/// What a backend received: the request as the gateway forwarded it.
/// </summary>
public sealed record EchoResponse(
    string Service,
    string Method,
    string Path,
    string Query,
    Dictionary<string, string> Headers,
    string Body);
