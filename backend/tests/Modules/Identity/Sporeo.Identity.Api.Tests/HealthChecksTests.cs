// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Sporeo.Identity.Api.Tests;

public sealed class HealthChecksTests(IdentityApiFactory factory) : IClassFixture<IdentityApiFactory>
{
    [Fact]
    public void BusHealthCheck_ShouldStayOutOfReadiness()
    {
        // Sign-in never needs the broker and the outbox keeps the events, so a broker outage must not take
        // the Identity service out of rotation.
        var registrations = factory.Services.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations;

        registrations.Should().Contain(registration => registration.Tags.Contains("masstransit"))
            .And.NotContain(registration => registration.Tags.Contains("masstransit") && registration.Tags.Contains("ready"));
    }
}
