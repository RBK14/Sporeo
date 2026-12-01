// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Sporeo.BuildingBlocks.Infrastructure.Health;

/// <summary>
/// Health check that sends one GET to an upstream HTTP endpoint and reports whether it answered with a success status.
/// The result is kept for the cache duration and concurrent calls share one in-flight request,
/// so frequent health probes do not add traffic to a rate-limited upstream.
/// </summary>
public sealed class HttpEndpointHealthCheck : IHealthCheck
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly TimeProvider _timeProvider;
    private readonly string _clientName;
    private readonly string _displayName;
    private readonly Func<Uri> _endpoint;
    private readonly TimeSpan _cacheDuration;
    private readonly Lock _lock = new();

    private Task<CachedResult>? _current;

    /// <summary>
    /// Initializes a new instance of the <see cref="HttpEndpointHealthCheck"/> class.
    /// </summary>
    /// <param name="httpClientFactory">Creates the client named by <see cref="HttpClientName"/>.</param>
    /// <param name="timeProvider">The clock used to expire the cached result.</param>
    /// <param name="name">The health check name, which also names the HTTP client.</param>
    /// <param name="displayName">The upstream name used in result descriptions.</param>
    /// <param name="endpoint">Returns the URL to check; called on every check so it can read current options.</param>
    /// <param name="cacheDuration">How long a result is returned without sending a new request.</param>
    public HttpEndpointHealthCheck(
        IHttpClientFactory httpClientFactory,
        TimeProvider timeProvider,
        string name,
        string displayName,
        Func<Uri> endpoint,
        TimeSpan cacheDuration)
    {
        ArgumentNullException.ThrowIfNull(httpClientFactory);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        ArgumentNullException.ThrowIfNull(endpoint);
        ArgumentOutOfRangeException.ThrowIfLessThan(cacheDuration, TimeSpan.Zero);

        _httpClientFactory = httpClientFactory;
        _timeProvider = timeProvider;
        _clientName = HttpClientName(name);
        _displayName = displayName;
        _endpoint = endpoint;
        _cacheDuration = cacheDuration;
    }

    /// <summary>
    /// Gets the name of the HTTP client used by the health check with the given name.
    /// </summary>
    /// <param name="checkName">The health check name.</param>
    /// <returns>The HTTP client name.</returns>
    public static string HttpClientName(string checkName) => $"health:{checkName}";

    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        Task<CachedResult> check;
        lock (_lock)
        {
            // A check still running is shared; a finished one is reused until it expires.
            if (_current is null ||
                (_current.IsCompleted && _timeProvider.GetElapsedTime(_current.Result.Timestamp) >= _cacheDuration))
            {
                _current = RunCheckAsync();
            }

            check = _current;
        }

        // The shared check ignores the caller's token: one canceled caller must not cancel it for the others.
        var cached = await check.WaitAsync(cancellationToken);

        return cached.Result;
    }

    private async Task<CachedResult> RunCheckAsync()
    {
        HealthCheckResult result;
        try
        {
            var client = _httpClientFactory.CreateClient(_clientName);
            using var response = await client.GetAsync(_endpoint(), CancellationToken.None);

            result = response.IsSuccessStatusCode
                ? HealthCheckResult.Healthy($"{_displayName} is reachable.", CreateData())
                : HealthCheckResult.Degraded(
                    $"{_displayName} returned {(int)response.StatusCode}.",
                    data: CreateData());
        }
        catch (Exception ex)
        {
            result = HealthCheckResult.Degraded($"{_displayName} is unreachable.", ex, CreateData());
        }

        return new CachedResult(result, _timeProvider.GetTimestamp());
    }

    private Dictionary<string, object> CreateData() => new()
    {
        ["checkedAt"] = _timeProvider.GetUtcNow()
    };

    private sealed record CachedResult(HealthCheckResult Result, long Timestamp);
}
