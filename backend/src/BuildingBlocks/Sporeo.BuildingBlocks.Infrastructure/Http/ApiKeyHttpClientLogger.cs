// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.Http.Logging;
using Microsoft.Extensions.Logging;

namespace Sporeo.BuildingBlocks.Infrastructure.Http;

/// <summary>
/// Logs the requests of a client with an API key from outside its handlers, before <see cref="ApiKeyHandler"/> sets
/// the key: the method, the URI without its query, the status and the duration.
/// </summary>
/// <remarks>
/// <see cref="ApiKeyHandler"/> changes the URI of the request it is given, so the URI is read when the request starts
/// and kept in the context; at its end the request already carries the key. The query is left out like in the default
/// logger of the factory, since it may carry the data of a user.
/// </remarks>
internal sealed partial class ApiKeyHttpClientLogger(ILogger logger) : IHttpClientLogger
{
    /// <inheritdoc />
    public object? LogRequestStart(HttpRequestMessage request)
    {
        var context = new RequestContext(request.Method.Method, Redact(request.RequestUri));
        LogStart(logger, context.Method, context.Uri);

        return context;
    }

    /// <inheritdoc />
    public void LogRequestStop(
        object? context,
        HttpRequestMessage request,
        HttpResponseMessage response,
        TimeSpan elapsed)
    {
        var started = (RequestContext)context!;
        LogStop(logger, started.Method, started.Uri, elapsed.TotalMilliseconds, (int)response.StatusCode);
    }

    /// <inheritdoc />
    public void LogRequestFailed(
        object? context,
        HttpRequestMessage request,
        HttpResponseMessage? response,
        Exception exception,
        TimeSpan elapsed)
    {
        var started = (RequestContext)context!;
        LogFailed(logger, exception, started.Method, started.Uri, elapsed.TotalMilliseconds);
    }

    private static string Redact(Uri? uri) =>
        uri switch
        {
            null => string.Empty,
            { IsAbsoluteUri: false } => uri.OriginalString.Split('?')[0],
            _ when string.IsNullOrEmpty(uri.Query) => uri.GetLeftPart(UriPartial.Path),
            _ => $"{uri.GetLeftPart(UriPartial.Path)}?*"
        };

    [LoggerMessage(EventId = 100, Level = LogLevel.Information, Message = "Start processing HTTP request {HttpMethod} {Uri}")]
    private static partial void LogStart(ILogger logger, string httpMethod, string uri);

    [LoggerMessage(
        EventId = 101,
        Level = LogLevel.Information,
        Message = "End processing HTTP request {HttpMethod} {Uri} after {ElapsedMilliseconds}ms - {StatusCode}")]
    private static partial void LogStop(
        ILogger logger,
        string httpMethod,
        string uri,
        double elapsedMilliseconds,
        int statusCode);

    [LoggerMessage(
        EventId = 102,
        Level = LogLevel.Warning,
        Message = "HTTP request {HttpMethod} {Uri} failed after {ElapsedMilliseconds}ms")]
    private static partial void LogFailed(
        ILogger logger,
        Exception exception,
        string httpMethod,
        string uri,
        double elapsedMilliseconds);

    private sealed record RequestContext(string Method, string Uri);
}
