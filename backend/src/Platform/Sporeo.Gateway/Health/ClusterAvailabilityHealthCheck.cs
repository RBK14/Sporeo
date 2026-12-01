// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.Diagnostics.HealthChecks;
using Yarp.ReverseProxy;

namespace Sporeo.Gateway.Health;

/// <summary>
/// Reports the clusters that have no destination to forward to, as the active health checks of YARP left them. It
/// reads the state the proxy keeps in memory and calls no service, so a probe of <c>/health</c>, which is not rate
/// limited, cannot make traffic to the services.
/// </summary>
/// <remarks>
/// A cluster without destinations makes the gateway <see cref="HealthStatus.Degraded"/>, never unhealthy: a service
/// that is down is no reason for the orchestrator to restart the gateway in front of it, which still answers its other
/// routes and the 503 of that one.
/// </remarks>
internal sealed class ClusterAvailabilityHealthCheck(IProxyStateLookup proxy) : IHealthCheck
{
    /// <summary>
    /// The name the check is registered under.
    /// </summary>
    public const string Name = "clusters";

    /// <inheritdoc />
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var unavailable = proxy.GetClusters()
            .Where(cluster => cluster.DestinationsState.AvailableDestinations.Count == 0)
            .Select(cluster => cluster.ClusterId)
            .Order(StringComparer.Ordinal)
            .ToArray();

        // The default writer of the health endpoints shows only the status, so the cluster names stay internal.
        return Task.FromResult(unavailable.Length == 0
            ? HealthCheckResult.Healthy("Every cluster has an available destination.")
            : HealthCheckResult.Degraded(
                $"No available destination in: {string.Join(", ", unavailable)}.",
                data: new Dictionary<string, object> { ["clusters"] = unavailable }));
    }
}
