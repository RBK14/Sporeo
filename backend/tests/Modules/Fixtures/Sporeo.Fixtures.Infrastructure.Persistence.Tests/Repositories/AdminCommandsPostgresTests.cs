// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text.Json;
using FluentAssertions;
using MediatR;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.Fixtures.Application.Common.ReadModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Serialization;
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
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using Sporeo.Testing.MassTransit;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

[Collection(FixturesPostgresCollection.Name)]
public sealed class AdminCommandsPostgresTests
{
    private const string DatabaseName = "SporeoFixturesAdminCommandsTests";
    private static readonly DateTimeOffset StartDate = new(2026, 11, 1, 18, 0, 0, TimeSpan.Zero);

    // Domain events carry typed identifiers, which the event bus writes as GUID strings.
    private static readonly JsonSerializerOptions DomainEventJsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new TypedIdJsonConverterFactory() }
    };

    [Fact]
    public async Task FixtureRepository_GetLockTargets_ShouldReturnLeagueAndVenueIncludingDeletedFixtures()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_LockTargets");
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
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_VenueReads");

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
    public async Task SaveChanges_WithDomainEvent_ShouldWriteItToTheOutboxOfTheSameContext()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_DomainEventOutbox");
        var venue = Venue.CreateFromProvider("Stadium", TestProviders.Ref("venue-outbox", "provider")).Value;
        var domainEvent = venue.DomainEvents.OfType<VenueGeocodingRequestedDomainEvent>().Single();

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            scope.ServiceProvider.GetRequiredService<IUnitOfWork>().Should().BeSameAs(db);

            db.Venues.Add(venue);
            await db.SaveChangesAsync();

            venue.DomainEvents.Should().BeEmpty();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var messages = await OutboxMessages.ReadAsync<VenueGeocodingRequestedDomainEvent>(
                db,
                domainEvent.EventId,
                DomainEventJsonOptions);

            messages.Should().ContainSingle().Which.Should().Be(domainEvent);
        }
    }

    [Fact]
    public async Task ExecuteInTransaction_WhenNotCommitted_ShouldWriteNeitherTheVenueNorItsDomainEvent()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_DomainEventRollback");
        var venue = Venue.CreateFromProvider("Stadium", TestProviders.Ref("venue-rollback", "provider")).Value;
        var eventId = venue.DomainEvents.OfType<VenueGeocodingRequestedDomainEvent>().Single().EventId;

        await using (var scope = provider.CreateAsyncScope())
        {
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();

            await unitOfWork.ExecuteInTransactionAsync(
                async ct =>
                {
                    db.Venues.Add(venue);
                    await db.SaveChangesAsync(ct);
                    return false;
                },
                shouldCommit: committed => committed);
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();

            (await db.Venues.AnyAsync(v => v.Id == venue.Id)).Should().BeFalse();
            (await OutboxMessages.ReadAsync<VenueGeocodingRequestedDomainEvent>(db, eventId, DomainEventJsonOptions))
                .Should().BeEmpty();
        }
    }

    [Fact]
    public async Task ExecuteInTransaction_WhenJoiningAndNotCommitted_ShouldLeaveNothingForTheOuterSave()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_JoinedRollback");
        var failed = Venue.CreateFromProvider("Unknown Stadium", TestProviders.Ref("venue-joined", "provider")).Value;
        failed.MarkGeocodingFailed(GeocodingStatus.NotFound, "Geocoding.NotFound");
        var added = Venue.CreateManually("Added Stadium").Value;

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            db.Venues.Add(failed);
            await db.SaveChangesAsync();
        }

        // As inside a consumer: the consumer outbox owns the transaction and saves the context once the consumer
        // returns, after the command has declined to commit.
        await using (var scope = provider.CreateAsyncScope())
        {
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();

            await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                await using var transaction = await db.Database.BeginTransactionAsync();

                await unitOfWork.ExecuteInTransactionAsync(
                    async _ =>
                    {
                        var venue = await db.Venues.SingleAsync(v => v.Id == failed.Id);
                        venue.RequestGeocodingRetry();
                        db.Venues.Add(added);
                        return false;
                    },
                    shouldCommit: committed => committed);

                await db.SaveChangesAsync();
                await transaction.CommitAsync();
            });
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var stored = await db.Venues.AsNoTracking().SingleAsync(v => v.Id == failed.Id);

            stored.GeocodingStatus.Should().Be(GeocodingStatus.NotFound);
            (await db.Venues.AnyAsync(v => v.Id == added.Id)).Should().BeFalse();
            // Only the first geocoding request written when the venue was saved; neither the retry nor the added venue.
            (await OutboxMessages.ReadAsync<VenueGeocodingRequestedDomainEvent>(db, jsonOptions: DomainEventJsonOptions))
                .Should().ContainSingle()
                .Which.Should().Match<VenueGeocodingRequestedDomainEvent>(message =>
                    message.VenueId == failed.Id && !message.IgnoreCachedMiss);
        }
    }

    [Fact]
    public async Task ExecuteInTransaction_WhenJoiningAndNotCommitted_ShouldNotLetTheOuterSaveWriteOwnedChanges()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_JoinedOwnedRollback");
        var original = Address.Create("Old St 1", "Warsaw", "Poland").Value;
        var venue = Venue.CreateManually("Owned Stadium", original).Value;

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            db.Venues.Add(venue);
            await db.SaveChangesAsync();
        }

        // The command replaces the owned address and coordinates, then declines to commit; the outer save of the
        // consumer outbox must not pick the replaced owned instances up again.
        await using (var scope = provider.CreateAsyncScope())
        {
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();

            await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                await using var transaction = await db.Database.BeginTransactionAsync();

                await unitOfWork.ExecuteInTransactionAsync(
                    async _ =>
                    {
                        var tracked = await db.Venues.SingleAsync(v => v.Id == venue.Id);
                        tracked.SetLocationManually(
                            Address.Create("New St 2", "Krakow", "Poland").Value,
                            Coordinates.Create(50.06, 19.94).Value);
                        return false;
                    },
                    shouldCommit: committed => committed);

                await db.SaveChangesAsync();
                await transaction.CommitAsync();
            });
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var stored = await db.Venues.AsNoTracking().SingleAsync(v => v.Id == venue.Id);

            stored.Address.Should().Be(original);
            stored.Coordinates.Should().BeNull();
        }
    }

    [Fact]
    public async Task UpdateFixtureMetadataAndChangeStatus_ShouldPersistThroughTransactionalPipeline()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Fixture");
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
                "Renamed",
                StartDate.AddDays(1),
                newVenue.Id));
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
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_CreateFixture");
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
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_VenueLocation");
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
                52.2, 21.0, null, "Warsaw", "Poland"));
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
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Retry");
        var failed = Venue.CreateFromProvider("Unknown Stadium", TestProviders.Ref("venue-failed", "provider")).Value;
        failed.MarkGeocodingFailed(GeocodingStatus.NotFound, "Geocoding.NotFound");
        var geocoded = Venue.CreateFromProvider("Known Stadium", TestProviders.Ref("venue-known", "provider"), coordinates: Coordinates.Create(52.2, 21.0).Value).Value;

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            db.Venues.AddRange(failed, geocoded);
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
            var messages = await OutboxMessages.ReadAsync<VenueGeocodingRequestedDomainEvent>(
                db,
                jsonOptions: DomainEventJsonOptions);

            stored.GeocodingStatus.Should().Be(GeocodingStatus.Pending);
            stored.GeocodingErrorCode.Should().BeNull();
            // The venue's first geocoding request was written when it was saved; only the retry bypasses cached misses.
            messages.Should().ContainSingle(message => message.IgnoreCachedMiss)
                .Which.VenueId.Should().Be(failed.Id);
        }
    }

    [Fact]
    public async Task CreateVenue_WithoutCoordinates_ShouldPersistManualVenueAndWriteOutboxMessage()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_CreateVenue");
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
            var messages = await OutboxMessages.ReadAsync<VenueGeocodingRequestedDomainEvent>(
                db,
                jsonOptions: DomainEventJsonOptions);

            stored.Name.Should().Be("National Stadium");
            stored.Address.Should().Be(Address.Create("Main St 1", "Warsaw", "Poland").Value);
            stored.Coordinates.Should().BeNull();
            stored.GeocodingStatus.Should().Be(GeocodingStatus.Pending);
            stored.IsManuallyEdited.Should().BeTrue();
            stored.ExternalProviderKey.Should().BeNull();
            messages.Should().ContainSingle(message => message.VenueId == venueId)
                .Which.IgnoreCachedMiss.Should().BeFalse();
        }
    }

    [Fact]
    public async Task UpdateVenueMetadata_ShouldPersistNameAndLockVenueFromSync()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_VenueMetadata");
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
            var result = await sender.Send(new UpdateVenueMetadataCommand(venue.Id, "PGE Narodowy"));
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
        var fixture = Fixture.CreateFromProvider(sport.Id, league.Id, null, "Team A vs Team B", StartDate, TestProviders.Ref("fixture-1", "provider"), venueId: venue.Id).Value;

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
