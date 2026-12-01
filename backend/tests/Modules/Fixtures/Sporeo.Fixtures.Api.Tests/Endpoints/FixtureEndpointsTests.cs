// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;

namespace Sporeo.Fixtures.Api.Tests.Endpoints;

public sealed class FixtureEndpointsTests : IClassFixture<FixturesApiFactory>
{
    private readonly FixturesApiFactory _factory;

    public FixtureEndpointsTests(FixturesApiFactory factory)
    {
        _factory = factory;
    }

    // Minimal APIs only throw on binding failures in Development by default – Production must answer the same way.
    [Theory]
    [InlineData("/api/v1/fixtures/nearby?latitude=51.5&longitude=-0.12", "RadiusInMeters", "Development")]
    [InlineData("/api/v1/fixtures/nearby?latitude=51.5&longitude=-0.12", "RadiusInMeters", "Production")]
    [InlineData("/api/v1/fixtures/nearby?latitude=abc&longitude=-0.12&radiusInMeters=1000", "Latitude", "Development")]
    [InlineData("/api/v1/fixtures/nearby?latitude=abc&longitude=-0.12&radiusInMeters=1000", "Latitude", "Production")]
    public async Task GetNearbyFixtures_WithUnboundParameter_ShouldReturnBadRequestProblem(
        string url,
        string parameter,
        string environment)
    {
        var client = _factory.WithWebHostBuilder(builder => builder.UseEnvironment(environment)).CreateClient();

        var response = await client.GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (response.Content.Headers.ContentType?.MediaType).Should().Be("application/problem+json");

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("status").GetInt32().Should().Be((int)HttpStatusCode.BadRequest);
        body.RootElement.GetProperty("title").GetString().Should().Be("The request is invalid.");
        body.RootElement.GetProperty("detail").GetString().Should().Contain(parameter);
    }
}
