using FluentAssertions;
using MediatR;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Common.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Outbox.Abstractions;
using Sporeo.Fixtures.Application.Fixtures.Commands.ChangeFixtureStatus;
using Sporeo.Fixtures.Application.Fixtures.Commands.CreateFixture;
using Sporeo.Fixtures.Application.Fixtures.Commands.UpdateFixtureMetadata;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Application.Fixtures.Queries.Common;
using Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtures;
using Sporeo.Fixtures.Application.Venues.Commands.CreateVenue;
using Sporeo.Fixtures.Application.Venues.Commands.RetryVenueGeocoding;
using Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueCoordinates;
using Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueMetadata;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.Enums;
using Sporeo.Fixtures.Domain.Venues.Events;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Fixtures.Infrastructure.Persistence.Outbox;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

[Collection(SqlServerCollection.Name)]
public sealed class AdminCommandsSqlServerTests
{
    private const string DatabaseName = "SporeoFixturesAdminCommandsTests";
    private static readonly DateTimeOffset StartDate = new(2026, 11, 1, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task FixtureRepository_GetLockTargets_ShouldReturnLeagueAndVenueIncludingDeletedFixtures()
    {
        await using var provider = await SqlServerTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_LockTargets");
        var seeded = await SeedAsync(provider);

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var fixture = await db.Fixtures.SingleAsync(f => f.Id == seeded.Fixture.Id);
            fixture.Delete();
            await db.SaveChangesAsync();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IFixtureRepository>();
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();

            var targets = await repository.GetLockTargetsAsync(seeded.Fixture.Id);

            targets.Should().Be(new FixtureLockTargets(seeded.League.Id, seeded.Venue.Id));
            db.ChangeTracker.Entries().Should().BeEmpty();
            (await repository.GetLockTargetsAsync(Domain.Fixtures.ValueObjects.FixtureId.New())).Should().BeNull();
        }
    }

    [Fact]
    public async Task VenueRepository_GetByIdsAndGeocodingInput_ShouldSkipDeletedVenues()
    {
        await using var provider = await SqlServerTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_VenueReads");

        var address = Address.Create("Main St 1", "Warsaw", "Poland").Value;
        var active = Venue.CreateFromProvider("Active", TestProviders.Ref("venue-active", "provider"), address).Value;
        var geocoded = Venue.CreateFromProvider("Geocoded", TestProviders.Ref("venue-geocoded", "provider"), coordinates: Coordinates.Create(52.2, 21.0).Value).Value;
        var deleted = Venue.CreateFromProvider("Deleted", TestProviders.Ref("venue-deleted", "provider")).Value;
        deleted.Delete();

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            db.Venues.AddRange(active, geocoded, deleted);
            await db.SaveChangesAsync();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IVenueRepository>();
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();

            var venues = await repository.GetByIdsAsync([active.Id, geocoded.Id, deleted.Id, VenueId.New(), active.Id]);
            venues.Select(venue => venue.Id).Should().BeEquivalentTo([active.Id, geocoded.Id]);

            db.ChangeTracker.Clear();
            (await repository.GetGeocodingInputAsync(active.Id))
                .Should().Be(new VenueGeocodingInput("Active", "Main St 1", "Warsaw", "Poland", HasCoordinates: false));
            (await repository.GetGeocodingInputAsync(geocoded.Id))
                .Should().Be(new VenueGeocodingInput("Geocoded", null, null, null, HasCoordinates: true));
            (await repository.GetGeocodingInputAsync(deleted.Id)).Should().BeNull();
            db.ChangeTracker.Entries().Should().BeEmpty();
        }
    }

    [Fact]
    public async Task DomainEventTypeRegistry_ShouldResolveVenueGeocodingRequestedEvent()
    {
        await using var provider = await SqlServerTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Registry");
        var registry = provider.GetRequiredService<IDomainEventTypeRegistry>();

        registry.GetTypeKey(new VenueGeocodingRequestedDomainEvent(VenueId.New()))
            .Should().Be(FixturesOutboxTypeKeys.VenueGeocodingRequestedDomainEvent);
        registry.TryResolve(FixturesOutboxTypeKeys.VenueGeocodingRequestedDomainEvent, out var type).Should().BeTrue();
        type.Should().Be(typeof(VenueGeocodingRequestedDomainEvent));
    }

    [Fact]
    public async Task UpdateFixtureMetadataAndChangeStatus_ShouldPersistThroughTransactionalPipeline()
    {
        await using var provider = await SqlServerTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Fixture");
        var seeded = await SeedAsync(provider);
        var newVenue = Venue.CreateManually("New Stadium").Value;

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            db.Venues.Add(newVenue);
            await db.SaveChangesAsync();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            var result = await sender.Send(new UpdateFixtureMetadataCommand(
                seeded.Fixture.Id,
                new UpdateFixtureMetadataDto("Renamed", StartDate.AddDays(1), newVenue.Id)));
            result.IsSuccess.Should().BeTrue();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            (await sender.Send(new ChangeFixtureStatusCommand(seeded.Fixture.Id, FixtureStatus.Cancelled))).IsSuccess.Should().BeTrue();
            (await sender.Send(new ChangeFixtureStatusCommand(seeded.Fixture.Id, FixtureStatus.Cancelled))).IsSuccess.Should().BeTrue();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            (await db.Fixtures.AsNoTracking().SingleAsync(f => f.Id == seeded.Fixture.Id))
                .Status.Should().Be(FixtureStatus.Cancelled);

            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            (await sender.Send(new ChangeFixtureStatusCommand(seeded.Fixture.Id, FixtureStatus.Postponed))).IsSuccess.Should().BeTrue();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var fixture = await db.Fixtures.AsNoTracking().SingleAsync(f => f.Id == seeded.Fixture.Id);

            fixture.Name.Should().Be("Renamed");
            fixture.StartDate.Should().Be(StartDate.AddDays(1));
            fixture.VenueId.Should().Be(newVenue.Id);
            fixture.Status.Should().Be(FixtureStatus.Postponed);
            fixture.IsManuallyEdited.Should().BeTrue();
        }
    }

    [Fact]
    public async Task CreateFixture_ShouldPersistLocalFixtureThroughTransactionalPipeline()
    {
        await using var provider = await SqlServerTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_CreateFixture");
        var seeded = await SeedAsync(provider);

        FixtureId fixtureId;
        await using (var scope = provider.CreateAsyncScope())
        {
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            var result = await sender.Send(new CreateFixtureCommand(
                seeded.Sport.Id,
                seeded.League.Id,
                null,
                "Local Derby",
                StartDate.AddDays(3),
                seeded.Venue.Id));
            result.IsSuccess.Should().BeTrue();
            fixtureId = result.Value;
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var fixture = await db.Fixtures.AsNoTracking().SingleAsync(f => f.Id == fixtureId);

            fixture.SportId.Should().Be(seeded.Sport.Id);
            fixture.LeagueId.Should().Be(seeded.League.Id);
            fixture.SeasonId.Should().BeNull();
            fixture.VenueId.Should().Be(seeded.Venue.Id);
            fixture.Name.Should().Be("Local Derby");
            fixture.StartDate.Should().Be(StartDate.AddDays(3));
            fixture.Status.Should().Be(FixtureStatus.Scheduled);
            fixture.ExternalProviderKey.Should().BeNull();

            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            var localOnly = await sender.Send(new GetAdminFixturesQuery(
                new PaginationParams(1, 10),
                new AdminFixtureFilters(SyncStates: [SyncState.LocalOnly])));
            localOnly.Value.Items.Should().ContainSingle().Which.Id.Should().Be(fixtureId);
        }
    }

    [Fact]
    public async Task UpdateVenueCoordinates_ShouldPersistLocationAndSpatialColumn()
    {
        await using var provider = await SqlServerTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_VenueLocation");
        var venue = Venue.CreateFromProvider("Stadium", TestProviders.Ref("venue-location", "provider")).Value;

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            db.Venues.Add(venue);
            await db.SaveChangesAsync();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            var result = await sender.Send(new UpdateVenueCoordinatesCommand(
                venue.Id,
                new UpdateVenueCoordinatesDto(52.2, 21.0, null, "Warsaw", "Poland")));
            result.IsSuccess.Should().BeTrue();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var stored = await db.Venues.AsNoTracking().SingleAsync(v => v.Id == venue.Id);
            var location = await db.Venues
                .Where(v => v.Id == venue.Id)
                .Select(v => EF.Property<NetTopologySuite.Geometries.Point?>(v, "Location"))
                .SingleAsync();

            stored.Coordinates.Should().Be(Coordinates.Create(52.2, 21.0).Value);
            stored.Address!.City.Should().Be("Warsaw");
            stored.GeocodingStatus.Should().Be(GeocodingStatus.Resolved);
            stored.IsManuallyEdited.Should().BeTrue();
            location.Should().NotBeNull();
        }
    }

    [Fact]
    public async Task RetryVenueGeocoding_ShouldResetStatusAndWriteOutboxMessage()
    {
        await using var provider = await SqlServerTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Retry");
        var failed = Venue.CreateFromProvider("Unknown Stadium", TestProviders.Ref("venue-failed", "provider")).Value;
        failed.MarkGeocodingFailed(GeocodingStatus.NotFound, "Geocoding.NotFound");
        var geocoded = Venue.CreateFromProvider("Known Stadium", TestProviders.Ref("venue-known", "provider"), coordinates: Coordinates.Create(52.2, 21.0).Value).Value;

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            db.Venues.AddRange(failed, geocoded);
            await db.SaveChangesAsync();
            db.OutboxMessages.RemoveRange(db.OutboxMessages);
            await db.SaveChangesAsync();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            var result = await sender.Send(new RetryVenueGeocodingCommand([failed.Id, geocoded.Id]));

            result.IsSuccess.Should().BeTrue();
            result.Value.Should().Be(new RetryVenueGeocodingResultDto(Queued: 1, Skipped: 1));
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var stored = await db.Venues.AsNoTracking().SingleAsync(v => v.Id == failed.Id);
            var messages = await db.OutboxMessages.AsNoTracking().ToListAsync();

            stored.GeocodingStatus.Should().Be(GeocodingStatus.Pending);
            stored.GeocodingErrorCode.Should().BeNull();
            messages.Should().ContainSingle()
                .Which.Type.Should().Be(FixturesOutboxTypeKeys.VenueGeocodingRequestedDomainEvent);
        }
    }

    [Fact]
    public async Task CreateVenue_WithoutCoordinates_ShouldPersistManualVenueAndWriteOutboxMessage()
    {
        await using var provider = await SqlServerTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_CreateVenue");
        VenueId venueId;

        await using (var scope = provider.CreateAsyncScope())
        {
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            var result = await sender.Send(new CreateVenueCommand("National Stadium", "Main St 1", "Warsaw", "Poland", null, null));

            result.IsSuccess.Should().BeTrue();
            venueId = result.Value;
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var stored = await db.Venues.AsNoTracking().SingleAsync(v => v.Id == venueId);
            // The initialized database already holds outbox messages of its seed data.
            var messages = await db.OutboxMessages.AsNoTracking()
                .Where(message => message.Type == FixturesOutboxTypeKeys.VenueCreatedDomainEvent)
                .ToListAsync();

            stored.Name.Should().Be("National Stadium");
            stored.Address.Should().Be(Address.Create("Main St 1", "Warsaw", "Poland").Value);
            stored.Coordinates.Should().BeNull();
            stored.GeocodingStatus.Should().Be(GeocodingStatus.Pending);
            stored.IsManuallyEdited.Should().BeTrue();
            stored.ExternalProviderKey.Should().BeNull();
            messages.Should().ContainSingle(message => message.Content.Contains(venueId.Value.ToString()));
        }
    }

    [Fact]
    public async Task UpdateVenueMetadata_ShouldPersistNameAndLockVenueFromSync()
    {
        await using var provider = await SqlServerTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_VenueMetadata");
        var venue = Venue.CreateFromProvider("Stadium", TestProviders.Ref("venue-metadata", "provider"), coordinates: Coordinates.Create(52.2, 21.0).Value).Value;

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            db.Venues.Add(venue);
            await db.SaveChangesAsync();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            var result = await sender.Send(new UpdateVenueMetadataCommand(venue.Id, new UpdateVenueMetadataDto("PGE Narodowy")));
            result.IsSuccess.Should().BeTrue();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var stored = await db.Venues.AsNoTracking().SingleAsync(v => v.Id == venue.Id);

            stored.Name.Should().Be("PGE Narodowy");
            stored.Coordinates.Should().Be(Coordinates.Create(52.2, 21.0).Value);
            stored.IsManuallyEdited.Should().BeTrue();
        }
    }

    private static async Task<SeededCatalog> SeedAsync(ServiceProvider provider)
    {
        var sport = Sport.Create("Football", TestProviders.Ref("sport-1", "provider")).Value;
        var league = League.CreateFromProvider(sport.Id, "Premier League", "England", TestProviders.Ref("league-1", "provider"), isMonitored: false).Value;
        var venue = Venue.CreateFromProvider("Old Stadium", TestProviders.Ref("venue-1", "provider"), coordinates: Coordinates.Create(51.5, -0.1).Value).Value;
        var fixture = Fixture.CreateFromProvider(sport.Id, league.Id, null, "Team A vs Team B", StartDate, TestProviders.Ref("fixture-1", "provider")).Value;
        fixture.AssignVenue(venue.Id);

        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
        db.Sports.Add(sport);
        db.Leagues.Add(league);
        db.Venues.Add(venue);
        db.Fixtures.Add(fixture);
        await db.SaveChangesAsync();

        return new SeededCatalog(league, venue, fixture, sport);
    }

    private sealed record SeededCatalog(League League, Venue Venue, Fixture Fixture, Sport Sport);
}
