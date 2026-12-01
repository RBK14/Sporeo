// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using FluentAssertions;

namespace Sporeo.Identity.Api.Tests;

public sealed class HealthEndpointsTests(IdentityApiFactory factory) : IClassFixture<IdentityApiFactory>
{
    [Theory]
    [InlineData("/health")]
    [InlineData("/alive")]
    public async Task HealthEndpoint_ShouldReturnOk(string path)
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task BusHealthEndpoint_WhenBusIsStopped_ShouldReturnServiceUnavailable()
    {
        // The factory never starts the bus: /health stays healthy, while /health/bus reports the broker.
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health/bus");

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }
}
