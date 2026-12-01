// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Api.Proxies;
using IPNetwork = System.Net.IPNetwork;

namespace Sporeo.BuildingBlocks.Api.Tests.Proxies;

public class ForwardedHeadersRegistrationTests
{
    [Fact]
    public void ForwardedHeadersOptions_WithoutConfiguration_ShouldTrustNobody()
    {
        using var provider = BuildProvider([]);

        var forwarded = provider.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;

        // The defaults would trust loopback, so a client on the same machine could fake its address.
        forwarded.KnownProxies.Should().BeEmpty();
        forwarded.KnownIPNetworks.Should().BeEmpty();
    }

    [Fact]
    public void ForwardedHeadersOptions_ShouldTrustOnlyTheConfiguredProxiesAndNetworks()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["ForwardedHeaders:KnownProxies:0"] = "10.0.0.4",
            ["ForwardedHeaders:KnownProxies:1"] = "::1",
            ["ForwardedHeaders:KnownNetworks:0"] = "127.0.0.0/8",
            ["ForwardedHeaders:KnownNetworks:1"] = "fd00::/8"
        });

        var forwarded = provider.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;

        forwarded.KnownProxies.Should().Equal(IPAddress.Parse("10.0.0.4"), IPAddress.IPv6Loopback);
        forwarded.KnownIPNetworks.Should().Equal(IPNetwork.Parse("127.0.0.0/8"), IPNetwork.Parse("fd00::/8"));
    }

    [Fact]
    public void ForwardedHeadersOptions_ShouldForwardOnlyTheClientAddressAndScheme()
    {
        using var provider = BuildProvider([]);

        var forwarded = provider.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;

        forwarded.ForwardedHeaders.Should().Be(ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);
    }

    [Theory]
    [InlineData("KnownProxies", "gateway")]
    [InlineData("KnownProxies", "10.0.0.0/24")]
    [InlineData("KnownNetworks", "10.0.0.4")]
    [InlineData("KnownNetworks", "10.0.0.0/33")]
    public void Options_ShouldFailValidation_WhenAnEntryDoesNotParse(string list, string entry)
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            [$"ForwardedHeaders:{list}:0"] = entry
        });

        var act = () => provider.GetRequiredService<IOptions<TrustedProxyOptions>>().Value;

        act.Should().Throw<OptionsValidationException>()
            .WithMessage($"*ForwardedHeaders:{list}*'{entry}'*");
    }

    private static ServiceProvider BuildProvider(Dictionary<string, string?> values)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        var services = new ServiceCollection();
        services.AddBuildingBlocksForwardedHeaders(configuration);

        return services.BuildServiceProvider();
    }
}
