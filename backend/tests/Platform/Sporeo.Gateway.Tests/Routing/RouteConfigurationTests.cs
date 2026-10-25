using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.Gateway.Tests.Infrastructure;
using Yarp.ReverseProxy;

namespace Sporeo.Gateway.Tests.Routing;

public sealed class RouteConfigurationTests(GatewayApiFactory factory) : IClassFixture<GatewayApiFactory>
{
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
            // Routes are explicit: a catch-all from the root would send unknown paths to a service.
            route.Match.Path.Should().MatchRegex(@"^/[^{]+/\{\*\*rest\}$", $"route {route.RouteId} must have a fixed prefix");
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
            ["fixtures-admin"] = AuthorizationPolicies.Admin
        };
        var proxy = factory.Services.GetRequiredService<IProxyStateLookup>();

        var policies = proxy.GetRoutes().ToDictionary(route => route.Config.RouteId, route => route.Config.AuthorizationPolicy);

        policies.Should().BeEquivalentTo(expected);
    }
}
