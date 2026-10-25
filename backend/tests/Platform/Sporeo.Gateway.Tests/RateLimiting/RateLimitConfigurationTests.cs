using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Api.RateLimiting;
using Sporeo.Gateway.RateLimiting;
using Sporeo.Gateway.Tests.Infrastructure;

namespace Sporeo.Gateway.Tests.RateLimiting;

public sealed class RateLimitConfigurationTests(GatewayApiFactory factory) : IClassFixture<GatewayApiFactory>
{
    // The gateway limits all the traffic of a client, so it must leave room well above any single limit of a service.
    private const int Margin = 2;

    public static TheoryData<string, string> ServiceLimitSections => new()
    {
        { "ServiceSettings/identity.appsettings.json", "Identity:RateLimiting" },
        { "ServiceSettings/location.appsettings.json", "Search:RateLimiting" }
    };

    [Theory]
    [MemberData(nameof(ServiceLimitSections))]
    public void GatewayLimits_ShouldStayWellAboveEveryLimitOfTheServices(string settingsFile, string section)
    {
        // A limit added to a service is checked here too. Within a window of any length the gateway lets a client
        // send at least its PermitLimit, so comparing the permits is enough.
        var gateway = factory.Services.GetRequiredService<IOptions<GatewayRateLimitOptions>>().Value;
        var serviceLimits = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, settingsFile))
            .Build()
            .GetSection(section)
            .GetChildren()
            .ToDictionary(limit => limit.Key, limit => limit.Get<SlidingWindowLimit>()!);

        serviceLimits.Should().NotBeEmpty();
        serviceLimits.Should().AllSatisfy(limit =>
        {
            gateway.Anonymous.PermitLimit.Should().BeGreaterThanOrEqualTo(
                Margin * limit.Value.PermitLimit,
                $"the gateway must not stop an address before {section}:{limit.Key}");
            gateway.Authenticated.PermitLimit.Should().BeGreaterThanOrEqualTo(
                Margin * limit.Value.PermitLimit,
                $"the gateway must not stop a user before {section}:{limit.Key}");
        });
    }
}
