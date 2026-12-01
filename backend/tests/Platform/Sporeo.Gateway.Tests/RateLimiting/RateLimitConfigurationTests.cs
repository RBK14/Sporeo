// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

extern alias IdentityApi;
extern alias LocationApi;

using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Api.RateLimiting;
using Sporeo.Gateway.RateLimiting;
using Sporeo.Gateway.Tests.Infrastructure;
using IdentityRateLimitOptions = IdentityApi::Sporeo.Identity.Api.Configuration.IdentityRateLimitOptions;
using SearchRateLimitOptions = LocationApi::Sporeo.Location.Api.Configuration.SearchRateLimitOptions;

namespace Sporeo.Gateway.Tests.RateLimiting;

public sealed class RateLimitConfigurationTests(GatewayApiFactory factory) : IClassFixture<GatewayApiFactory>
{
    // The gateway limits all the traffic of a client, so it must leave room well above any single limit of a service.
    private const int Margin = 2;

    public static TheoryData<string, string, Type> ServiceLimitOptions => new()
    {
        { "ServiceSettings/identity.appsettings.json", IdentityRateLimitOptions.SectionName, typeof(IdentityRateLimitOptions) },
        { "ServiceSettings/location.appsettings.json", SearchRateLimitOptions.SectionName, typeof(SearchRateLimitOptions) }
    };

    [Theory]
    [MemberData(nameof(ServiceLimitOptions))]
    public void GatewayLimits_ShouldStayWellAboveEveryLimitOfTheServices(string settingsFile, string section, Type optionsType)
    {
        // The limits a service runs with: the defaults of its options, overridden by its appsettings.json. Every limit
        // of the options is read, so a limit added to a service is checked here too. Within a window of any length the
        // gateway lets a client send at least its PermitLimit, so comparing the permits is enough.
        var gateway = factory.Services.GetRequiredService<IOptions<GatewayRateLimitOptions>>().Value;
        var options = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, settingsFile))
            .Build()
            .GetSection(section)
            .Get(optionsType) ?? Activator.CreateInstance(optionsType)!;
        var serviceLimits = optionsType.GetProperties()
            .Where(property => property.PropertyType == typeof(SlidingWindowLimit))
            .ToDictionary(property => property.Name, property => (SlidingWindowLimit)property.GetValue(options)!);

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
