// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.BuildingBlocks.Infrastructure.Http;

/// <summary>
/// Inserts a provider API key into the request immediately before sending,
/// keeping the key out of <see cref="HttpClient.BaseAddress"/>, request URIs built by callers
/// and configuration snapshots used by telemetry.
/// </summary>
/// <param name="apiKeyAccessor">Reads the current key on every request, so a rotated key applies without a restart.</param>
/// <param name="placement">Where the key goes in the request.</param>
/// <param name="providerName">The provider name used in error messages.</param>
public sealed class ApiKeyHandler(
    Func<string?> apiKeyAccessor,
    ApiKeyPlacement placement,
    string providerName) : DelegatingHandler
{
    /// <inheritdoc />
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var apiKey = apiKeyAccessor();
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException($"{providerName} API key is not configured.");

        switch (placement.Location)
        {
            case ApiKeyLocation.PathPlaceholder:
                request.RequestUri = ReplacePathPlaceholder(GetRequestUri(request), placement.Name, apiKey);
                break;
            case ApiKeyLocation.QueryParameter:
                request.RequestUri = SetQueryParameter(GetRequestUri(request), placement.Name, apiKey);
                break;
            case ApiKeyLocation.Header:
                request.Headers.Remove(placement.Name);
                request.Headers.TryAddWithoutValidation(placement.Name, apiKey);
                break;
            default:
                throw new InvalidOperationException($"Unsupported API key location '{placement.Location}'.");
        }

        return base.SendAsync(request, cancellationToken);
    }

    private Uri GetRequestUri(HttpRequestMessage request) =>
        request.RequestUri ?? throw new InvalidOperationException($"{providerName} request URI is missing.");

    private static Uri ReplacePathPlaceholder(Uri requestUri, string placeholder, string apiKey)
    {
        var builder = new UriBuilder(requestUri);
        builder.Path = builder.Path.Replace(placeholder, apiKey.Trim('/'), StringComparison.Ordinal);

        return builder.Uri;
    }

    private static Uri SetQueryParameter(Uri requestUri, string name, string apiKey)
    {
        var builder = new UriBuilder(requestUri);
        var parameters = builder.Query
            .TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Where(parameter => !IsParameter(parameter, name))
            .Append($"{Uri.EscapeDataString(name)}={Uri.EscapeDataString(apiKey)}");

        builder.Query = string.Join('&', parameters);

        return builder.Uri;
    }

    private static bool IsParameter(string parameter, string name)
    {
        var separatorIndex = parameter.IndexOf('=');
        var parameterName = separatorIndex < 0 ? parameter : parameter[..separatorIndex];

        return string.Equals(Uri.UnescapeDataString(parameterName), name, StringComparison.Ordinal);
    }
}
