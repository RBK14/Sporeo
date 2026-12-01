// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.Gateway.Tests.Infrastructure;
using Yarp.ReverseProxy;

namespace Sporeo.Gateway.Tests.Routing;

public sealed class RouteConfigurationTests(GatewayApiFactory factory) : IClassFixture<GatewayApiFactory>
{
    private static readonly TimeSpan UpstreamHealthCheckTimeout = TimeSpan.FromSeconds(5);

    [Fact]
    public void EveryRoute_ShouldPointAtAKnownClusterWithAnExplicitPrefix()
    {
        var proxy = factory.Services.GetRequiredService<IProxyStateLookup>();
        var clusters = proxy.GetClusters().Select(cluster => cluster.ClusterId).ToArray();
        var routes = proxy.GetRoutes().Select(route => route.Config).ToArray();

        clusters.Should().BeEquivalentTo("identity", "fixtures", "location");
        routes.Should().NotBeEmpty();
        routes.Should().AllSatisfy(route =>
        {
            route.ClusterId.Should().BeOneOf(clusters);
            // Routes are explicit: a catch-all from the root would send unknown paths to a service. A route is either
            // a fixed prefix or, like the OpenAPI documents, a fixed path.
            route.Match.Path.Should().MatchRegex(
                @"^(/[^{]+/\{\*\*rest\}|/[^{}]+)$",
                $"route {route.RouteId} must have a fixed prefix or path");
        });
    }

    [Fact]
    public void EveryRoute_ShouldDeclareTheAuthorizationPolicyOfTheRouteMap()
    {
        // A new route fails here until its access is decided: a route without a policy would be anonymous by omission.
        var expected = new Dictionary<string, string>
        {
            ["identity-connect"] = "anonymous",
            ["identity-well-known"] = "anonymous",
            ["identity-auth"] = "anonymous",
            ["identity-me"] = "default",
            ["location-locations"] = "anonymous",
            ["fixtures-sports"] = "anonymous",
            ["fixtures-leagues"] = "anonymous",
            ["fixtures-fixtures"] = "anonymous",
            ["fixtures-venues"] = "anonymous",
            ["fixtures-admin"] = AuthorizationPolicies.Admin,
            // The OpenAPI documents of the API reference, exposed in Development, where the factory runs.
            ["identity-openapi"] = "anonymous",
            ["fixtures-openapi"] = "anonymous",
            ["location-openapi"] = "anonymous"
        };
        var proxy = factory.Services.GetRequiredService<IProxyStateLookup>();

        var policies = proxy.GetRoutes().ToDictionary(route => route.Config.RouteId, route => route.Config.AuthorizationPolicy);

        policies.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public void EveryCluster_ShouldCheckTheHealthOfItsServiceAndRefuseTrafficWithoutAHealthyDestination()
    {
        // A new cluster fails here until it has health checks: without them a service that is down would hold every
        // request until the connection fails or the timeout passes.
        var proxy = factory.Services.GetRequiredService<IProxyStateLookup>();

        proxy.GetClusters().Should().AllSatisfy(cluster =>
        {
            var healthCheck = cluster.Model.Config.HealthCheck;
            var because = $"cluster {cluster.ClusterId} must check the health of its service";

            healthCheck.Should().NotBeNull(because);
            healthCheck!.AvailableDestinationsPolicy.Should().Be("HealthyAndUnknown", because);
            healthCheck.Active!.Enabled.Should().BeTrue(because);
            // Readiness of the service, which does not depend on the broker or on the external providers.
            healthCheck.Active.Path.Should().Be("/health", because);
            // The checks of TheSportsDB and Nominatim behind /health time out after 5 seconds
            // (HealthChecksBuilderExtensions.DefaultTimeout), so a slow provider must not fail the probe.
            healthCheck.Active.Timeout.Should().BeGreaterThan(UpstreamHealthCheckTimeout, because);
            healthCheck.Active.Timeout.Should().BeLessThan(healthCheck.Active.Interval!.Value, because);
            // With one destination per cluster a passive check would keep a service out after it is back.
            (healthCheck.Passive?.Enabled ?? false).Should().BeFalse(because);
        });
    }

    [Fact]
    public void EveryRoute_ShouldKeepItsTimeoutWithinTheProxyLimit()
    {
        // Past 100 seconds YARP gives up on a silent service anyway (ActivityTimeout), so a longer route timeout would
        // never apply; Limits:RequestTimeout is validated the same way.
        var proxy = factory.Services.GetRequiredService<IProxyStateLookup>();

        proxy.GetRoutes().Should().AllSatisfy(route =>
            (route.Config.Timeout ?? TimeSpan.Zero).Should().BeLessThanOrEqualTo(
                TimeSpan.FromSeconds(100),
                $"route {route.Config.RouteId} cannot wait longer than the proxy"));
    }
}
