// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Fixtures.Queries.Common;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtures;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetNearbyFixtures;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using DomainCoordinates = Sporeo.Fixtures.Domain.Venues.ValueObjects.Coordinates;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

/// <summary>
/// PostgreSQL accepts only UTC instants in timestamptz, so values with another offset must be normalized on the way in.
/// </summary>
[Collection(FixturesPostgresCollection.Name)]
public sealed class UtcDatesPostgresTests
{
    private const string DatabaseName = "sporeo_fixtures_utc_tests";

    // 18:00 UTC, written with a +02:00 offset.
    private static readonly DateTimeOffset StartWithOffset = new(2026, 10, 1, 20, 0, 0, TimeSpan.FromHours(2));

    [Fact]
    public async Task SaveChanges_WithNonUtcStartDate_ShouldStoreTheSameInstantInUtc()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync(DatabaseName);
        var fixtureId = await SeedAsync(provider);

        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
        var fixture = await db.Fixtures.AsNoTracking().SingleAsync(f => f.Id == fixtureId);

        fixture.StartDate.UtcDateTime.Should().Be(new DateTime(2026, 10, 1, 18, 0, 0, DateTimeKind.Utc));
        fixture.StartDate.Offset.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public async Task NearbyFixtures_WithNonUtcDateFilters_ShouldCompareInstants()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_nearby");
        var fixtureId = await SeedAsync(provider);
        var sender = provider.GetRequiredService<ISender>();

        async Task<Guid[]> NearbyAsync(FixtureFilters filters)
        {
            var result = await sender.Send(new GetNearbyFixturesQuery(52.2297, 21.0122, 1_000, filters));
            result.IsSuccess.Should().BeTrue();
            return result.Value.Select(item => item.Id.Value).ToArray();
        }

        // The fixture starts at 20:00+02:00; the filters are one minute either side of it.
        (await NearbyAsync(new FixtureFilters(DateFrom: StartWithOffset.AddMinutes(-1)))).Should().Equal(fixtureId.Value);
        (await NearbyAsync(new FixtureFilters(DateFrom: StartWithOffset.AddMinutes(1)))).Should().BeEmpty();
        (await NearbyAsync(new FixtureFilters(DateTo: StartWithOffset.AddMinutes(1)))).Should().Equal(fixtureId.Value);
        (await NearbyAsync(new FixtureFilters(DateTo: StartWithOffset.AddMinutes(-1)))).Should().BeEmpty();
        (await NearbyAsync(new FixtureFilters(DateFrom: StartWithOffset.ToOffset(TimeSpan.FromHours(-5)).AddMinutes(-1))))
            .Should().Equal(fixtureId.Value);
    }

    [Fact]
    public async Task AdminFixtures_WithNonUtcDateFilters_ShouldCompareInstants()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_admin");
        var fixtureId = await SeedAsync(provider);
        var sender = provider.GetRequiredService<ISender>();

        async Task<int> CountAsync(AdminFixtureFilters filters)
        {
            var result = await sender.Send(new GetAdminFixturesQuery(new PaginationParams(1, 10), filters));
            result.IsSuccess.Should().BeTrue();
            return result.Value.Items.Count(item => item.Id == fixtureId);
        }

        (await CountAsync(new AdminFixtureFilters(DateFrom: StartWithOffset.AddMinutes(-1)))).Should().Be(1);
        (await CountAsync(new AdminFixtureFilters(DateFrom: StartWithOffset.AddMinutes(1)))).Should().Be(0);
        (await CountAsync(new AdminFixtureFilters(DateTo: StartWithOffset.AddMinutes(1)))).Should().Be(1);
        (await CountAsync(new AdminFixtureFilters(DateTo: StartWithOffset.AddMinutes(-1)))).Should().Be(0);
    }

    private static async Task<FixtureId> SeedAsync(ServiceProvider provider)
    {
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
        var sport = Sport.Create("Football").Value;
        var venue = Venue.CreateManually(
            "National Stadium",
            coordinates: DomainCoordinates.Create(52.2297, 21.0122).Value).Value;
        var fixture = Fixture.CreateManually(sport.Id, null, null, "Offset Match", StartWithOffset, venueId: venue.Id).Value;

        db.AddRange(sport, venue, fixture);
        await db.SaveChangesAsync();
        return fixture.Id;
    }
}
