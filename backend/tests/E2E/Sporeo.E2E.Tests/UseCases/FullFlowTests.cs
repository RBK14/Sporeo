// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.E2E.Tests.Clients;
using Sporeo.E2E.Tests.Infrastructure;

namespace Sporeo.E2E.Tests.UseCases;

// The whole path of a fixture, across the use cases: the administrator monitors a league (UC-05), the sync stores its
// fixture and the new venue (UC-08), the venue is geocoded (UC-10), and the fixture is found by the search of the
// mobile app around the venue (UC-01).
public sealed class FullFlowTests(E2EEnvironment environment) : SyncTest(environment)
{
    private const double Latitude = 54.3520;
    private const double Longitude = 18.6466;

    [Fact]
    public async Task A_fixture_of_the_provider_reaches_the_search_of_the_mobile_app()
    {
        var league = TakeLeague();
        var venue = new ProviderVenue(NewEventId(), UniqueName("Stadium"));
        await new GeocodingStubs(Stubs, venue.Name).NominatimFindsAsync(Latitude, Longitude, "Gdańsk");
        var next = new ProviderEvent(NewEventId(), "E2E Search vs Match", ProviderEvent.InDays(3), Venue: venue);
        await league.RespondShortTermAsync(past: [], next: [next]);

        await MonitorAsync(league);

        var fixtureId = (await FixtureAsync(next.Id)).Id;
        var found = await Eventually.Until(
            () => Admin.GetNearbyFixturesAsync(Latitude, Longitude),
            fixtures => fixtures.Any(f => f.Id == fixtureId),
            "the search around the venue finds the fixture");

        var fixture = found.Single(f => f.Id == fixtureId);
        fixture.VenueName.Should().Be(venue.Name);
        fixture.LeagueName.Should().Be(league.Name);
        fixture.DistanceInMeters.Should().BeLessThan(1);
    }
}
