using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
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
}
