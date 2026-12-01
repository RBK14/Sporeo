// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Sporeo.Fixtures.Application.Catalogs.Abstractions;
using Sporeo.Fixtures.Application.Catalogs.Refresh;

namespace Sporeo.Fixtures.Api.Tests.Endpoints;

public sealed class HealthEndpointTests : IClassFixture<FixturesApiFactory>
{
    private readonly FixturesApiFactory _factory;

    public HealthEndpointTests(FixturesApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Alive_ShouldReturnSuccess()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/alive");

        response.IsSuccessStatusCode.Should().BeTrue();
    }

    [Fact]
    public void BusHealthCheck_ShouldStayOutOfReadiness()
    {
        // The API only delivers its outbox, which keeps the domain events during a broker outage, so the outage
        // must not take the API out of rotation.
        var registrations = _factory.Services.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations;

        registrations.Should().Contain(registration => registration.Tags.Contains("masstransit"))
            .And.NotContain(registration => registration.Tags.Contains("masstransit") && registration.Tags.Contains("ready"));
    }

    [Fact]
    public void Readiness_ShouldNotDependOnTheExternalProvider()
    {
        // Only the worker calls TheSportsDB, so the readiness of the API, which the mobile app also uses, does not
        // depend on it.
        var registrations = _factory.Services.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations;

        registrations.Should().NotContain(registration => registration.Name == "thesportsdb");
    }

    [Fact]
    public void Composition_ShouldNotRegisterTheExternalProviderClient()
    {
        _factory.Services.GetService<IExternalProviderCatalogClient>().Should().BeNull();
        _factory.Services.GetService<ICatalogRefresher>().Should().BeNull();
    }
}
