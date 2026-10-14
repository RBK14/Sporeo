using System.Diagnostics;
using FluentAssertions;
using MediatR;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.QueryFilters;
using Sporeo.Fixtures.Application.Common.Locking;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Application.Fixtures.Commands.DeleteFixture;
using Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatch;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Application.Leagues.Commands.DeleteLeague;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Application.Sports.Commands.DeleteSport;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Application.Venues.Commands.DeleteVenue;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Common;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using AppErrors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

[Collection(SqlServerCollection.Name)]
public sealed class SoftDeleteSqlServerTests
{
    private const string DatabaseName = "SporeoFixturesSoftDeleteTests";

    [Fact]
    public async Task DeleteLeagueCommand_ShouldCascadeAtomicallyAndBeIdempotent()
    {
        await using var provider = await SqlServerTestDatabase.CreateInitializedProviderAsync(DatabaseName);

        LeagueId leagueId;
        Fixture leagueFixture, seasonFixture, otherFixture;
        Season season;

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var sport = Sport.Create("Football").Value;
            var league = League.CreateFromProvider(sport.Id, "Premier League", "England", TestProviders.Ref("league-1", "provider")).Value;
            var otherLeague = League.CreateManually(sport.Id, "Championship", "England").Value;
            season = Season.Create(league.Id, "2025/26").Value;
            leagueFixture = Fixture.CreateManually(sport.Id, league.Id, null, "A vs B", DateTimeOffset.UtcNow.AddDays(5)).Value;
            seasonFixture = Fixture.CreateManually(sport.Id, null, season.Id, "C vs D", DateTimeOffset.UtcNow.AddDays(6)).Value;
            otherFixture = Fixture.CreateManually(sport.Id, otherLeague.Id, null, "E vs F", DateTimeOffset.UtcNow.AddDays(7)).Value;

            db.AddRange(sport, league, otherLeague, season, leagueFixture, seasonFixture, otherFixture);
            await db.SaveChangesAsync();
            leagueId = league.Id;
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();

            (await sender.Send(new DeleteLeagueCommand(leagueId))).IsSuccess.Should().BeTrue();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();

            (await sender.Send(new DeleteLeagueCommand(leagueId))).IsSuccess.Should().BeTrue();

            var missingId = LeagueId.New();
            (await sender.Send(new DeleteLeagueCommand(missingId))).Error.Should().Be(Errors.League.NotFound(missingId));
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();

            var league = await db.Leagues.IncludeSoftDeleted().SingleAsync(l => l.Id == leagueId);
            league.IsDeleted.Should().BeTrue();
            league.IsMonitored.Should().BeFalse();
            league.DeletedOn.Should().NotBeNull();

            (await db.Seasons.IncludeSoftDeleted().SingleAsync(s => s.Id == season.Id)).IsDeleted.Should().BeTrue();

            var fixtures = await db.Fixtures.IncludeSoftDeleted().ToDictionaryAsync(f => f.Id);
            fixtures[leagueFixture.Id].IsDeleted.Should().BeTrue();
            fixtures[leagueFixture.Id].DeletedOn.Should().NotBeNull();
            fixtures[seasonFixture.Id].IsDeleted.Should().BeTrue();
            fixtures[otherFixture.Id].IsDeleted.Should().BeFalse();
        }
    }

    [Fact]
    public async Task DeleteVenueCommand_ShouldUnassignOnlyUpcomingFixtures()
    {
        await using var provider = await SqlServerTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Venue");

        Venue venue;
        Fixture upcoming, past, finished, postponed;

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var sport = Sport.Create("Football").Value;
            venue = Venue.CreateManually("Stadium").Value;
            upcoming = Fixture.CreateManually(sport.Id, null, null, "Upcoming", DateTimeOffset.UtcNow.AddDays(3)).Value;
            past = Fixture.CreateManually(sport.Id, null, null, "Past", DateTimeOffset.UtcNow.AddDays(-3)).Value;
            finished = Fixture.CreateManually(sport.Id, null, null, "Finished", DateTimeOffset.UtcNow.AddDays(3)).Value;
            postponed = Fixture.CreateManually(sport.Id, null, null, "Postponed", DateTimeOffset.UtcNow.AddDays(-3)).Value;
            foreach (var fixture in new[] { upcoming, past, finished, postponed })
                fixture.AssignVenue(venue.Id).IsSuccess.Should().BeTrue();
            finished.ChangeStatus(FixtureStatus.Finished).IsSuccess.Should().BeTrue();
            postponed.ChangeStatus(FixtureStatus.Postponed).IsSuccess.Should().BeTrue();

            db.AddRange(sport, venue, upcoming, past, finished, postponed);
            await db.SaveChangesAsync();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();

            (await sender.Send(new DeleteVenueCommand(venue.Id))).IsSuccess.Should().BeTrue();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();

            (await db.Venues.IncludeSoftDeleted().SingleAsync(v => v.Id == venue.Id)).IsDeleted.Should().BeTrue();

            var fixtures = await db.Fixtures.ToDictionaryAsync(f => f.Id);
            fixtures[upcoming.Id].VenueId.Should().BeNull();
            fixtures[postponed.Id].VenueId.Should().BeNull();
            fixtures[past.Id].VenueId.Should().Be(venue.Id);
            fixtures[finished.Id].VenueId.Should().Be(venue.Id);
        }
    }

    [Fact]
    public async Task DeleteLeagueCommand_WhenLeagueIsLockedBySync_ShouldReturnBusyAndPersistNothing()
    {
        await using var provider = await CreateProviderWithShortLockTimeoutAsync($"{DatabaseName}_Lock");

        LeagueId leagueId;
        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var sport = Sport.Create("Football").Value;
            var league = League.CreateManually(sport.Id, "Premier League", "England").Value;
            db.AddRange(sport, league);
            await db.SaveChangesAsync();
            leagueId = league.Id;
        }

        // Simulates a sync chunk holding the league lock in its transaction.
        await using (var holder = await LockHolder.StartAsync(
            provider,
            (catalogLock, ct) => catalogLock.AcquireLeaguesAsync([leagueId], LockPurpose.Synchronization, ct)))
        {
            await using var scope = provider.CreateAsyncScope();
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();

            (await sender.Send(new DeleteLeagueCommand(leagueId))).Error.Should().Be(AppErrors.Locking.ResourceBusy);
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            (await db.Leagues.SingleAsync(l => l.Id == leagueId)).IsDeleted.Should().BeFalse();

            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            (await sender.Send(new DeleteLeagueCommand(leagueId))).IsSuccess.Should().BeTrue();
        }
    }

    [Fact]
    public async Task DeleteVenueCommand_WhenVenueIsLockedBySync_ShouldReturnBusyAndPersistNothing()
    {
        await using var provider = await CreateProviderWithShortLockTimeoutAsync($"{DatabaseName}_VenueLock");

        VenueId venueId;
        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var venue = Venue.CreateManually("Stadium").Value;
            db.Add(venue);
            await db.SaveChangesAsync();
            venueId = venue.Id;
        }

        await using (var holder = await LockHolder.StartAsync(
            provider,
            (catalogLock, ct) => catalogLock.AcquireVenuesAsync([venueId], LockPurpose.Synchronization, ct)))
        {
            await using var scope = provider.CreateAsyncScope();
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();

            (await sender.Send(new DeleteVenueCommand(venueId))).Error.Should().Be(AppErrors.Locking.ResourceBusy);
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            (await db.Venues.SingleAsync(v => v.Id == venueId)).IsDeleted.Should().BeFalse();

            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            (await sender.Send(new DeleteVenueCommand(venueId))).IsSuccess.Should().BeTrue();
        }
    }

    [Fact]
    public async Task DeleteSportCommand_WhenSportIsLockedByCatalogUpdate_ShouldReturnBusy()
    {
        await using var provider = await CreateProviderWithShortLockTimeoutAsync($"{DatabaseName}_SportLock");

        SportId sportId;
        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var sport = Sport.Create("Football").Value;
            db.Add(sport);
            await db.SaveChangesAsync();
            sportId = sport.Id;
        }

        await using (var holder = await LockHolder.StartAsync(
            provider,
            (catalogLock, ct) => catalogLock.AcquireSportsAsync([sportId], LockPurpose.AdminCommand, ct)))
        {
            await using var scope = provider.CreateAsyncScope();
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();

            (await sender.Send(new DeleteSportCommand(sportId))).Error.Should().Be(AppErrors.Locking.ResourceBusy);
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            (await sender.Send(new DeleteSportCommand(sportId))).IsSuccess.Should().BeTrue();
        }
    }

    [Fact]
    public async Task DeleteSportCommand_WhenOneOfItsLeaguesIsLocked_ShouldReturnBusyAndPersistNothing()
    {
        await using var provider = await CreateProviderWithShortLockTimeoutAsync($"{DatabaseName}_MultiLock");

        SportId sportId;
        LeagueId firstLeagueId, secondLeagueId;
        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var sport = Sport.Create("Football").Value;
            var first = League.CreateManually(sport.Id, "Premier League", "England").Value;
            var second = League.CreateManually(sport.Id, "Championship", "England").Value;
            db.AddRange(sport, first, second);
            await db.SaveChangesAsync();
            (sportId, firstLeagueId, secondLeagueId) = (sport.Id, first.Id, second.Id);
        }

        // Whichever league sorts last is held, so the batched acquisition must stop part-way and report busy.
        var heldLeagueId = new[] { firstLeagueId, secondLeagueId }.MaxBy(id => id.Value)!;
        await using (var holder = await LockHolder.StartAsync(
            provider,
            (catalogLock, ct) => catalogLock.AcquireLeaguesAsync([heldLeagueId], LockPurpose.Synchronization, ct)))
        {
            await using var scope = provider.CreateAsyncScope();
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();

            (await sender.Send(new DeleteSportCommand(sportId))).Error.Should().Be(AppErrors.Locking.ResourceBusy);
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            (await db.Sports.SingleAsync(s => s.Id == sportId)).IsDeleted.Should().BeFalse();
            (await db.Leagues.CountAsync(l => l.SportId == sportId)).Should().Be(2);

            var sender = scope.ServiceProvider.GetRequiredService<ISender>();
            (await sender.Send(new DeleteSportCommand(sportId))).IsSuccess.Should().BeTrue();
            (await db.Leagues.CountAsync(l => l.SportId == sportId)).Should().Be(0);
        }
    }

    [Fact]
    public async Task AcquireLeagues_ShouldShareOneBudgetAcrossAllLocksOfTheCall()
    {
        await using var provider = await SqlServerTestDatabase.CreateInitializedProviderAsync(
            $"{DatabaseName}_LockBudget",
            new Dictionary<string, string?> { ["CatalogLock:AdminCommandTimeoutMilliseconds"] = "1000" });

        var (first, second) = await CreateTwoLeaguesAsync(provider);

        await using var holdFirst = await LockHolder.StartAsync(
            provider,
            (catalogLock, ct) => catalogLock.AcquireLeaguesAsync([first], LockPurpose.Synchronization, ct));
        await using var holdSecond = await LockHolder.StartAsync(
            provider,
            (catalogLock, ct) => catalogLock.AcquireLeaguesAsync([second], LockPurpose.Synchronization, ct));

        // The first lock frees up after ~600 ms; only the rest of the 1 000 ms budget is left for the second one.
        var releaseFirst = Task.Delay(600).ContinueWith(_ => holdFirst.DisposeAsync().AsTask()).Unwrap();

        await using var scope = provider.CreateAsyncScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var catalogLock = scope.ServiceProvider.GetRequiredService<ICatalogLock>();
        var elapsed = Stopwatch.StartNew();

        var result = await unitOfWork.ExecuteInTransactionAsync(
            ct => catalogLock.AcquireLeaguesAsync([first, second], LockPurpose.AdminCommand, ct),
            _ => false);

        elapsed.Stop();
        await releaseFirst;

        result.Error.Should().Be(AppErrors.Locking.ResourceBusy);
        // With a separate timeout per lock this would take ~1 600 ms.
        elapsed.ElapsedMilliseconds.Should().BeGreaterThan(900);
        elapsed.ElapsedMilliseconds.Should().BeLessThan(1_500);
    }

    [Fact]
    public async Task AcquireLeagues_ShouldRestoreTheCommandTimeoutOfTheContext()
    {
        await using var provider = await SqlServerTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_LockTimeout");
        var (leagueId, _) = await CreateTwoLeaguesAsync(provider);

        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
        var catalogLock = scope.ServiceProvider.GetRequiredService<ICatalogLock>();
        db.Database.SetCommandTimeout(17);

        var result = await db.ExecuteInTransactionAsync(
            ct => catalogLock.AcquireLeaguesAsync([leagueId], LockPurpose.AdminCommand, ct),
            _ => false);

        result.IsSuccess.Should().BeTrue();
        db.Database.GetCommandTimeout().Should().Be(17);
    }

    [Fact]
    public async Task LockLookups_ShouldReturnActiveVenueIdsAndDeletedSportIds()
    {
        await using var provider = await SqlServerTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_LockLookups");

        Venue activeVenue;
        Sport activeSport, deletedSport;
        League activeLeague, deletedLeague;
        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            activeVenue = Venue.CreateFromProvider("New", TestProviders.Ref("venue-1", "provider")).Value;
            var deletedVenue = Venue.CreateFromProvider("Old", TestProviders.Ref("venue-2", "provider")).Value;
            activeSport = Sport.Create("Football").Value;
            deletedSport = Sport.Create("Rugby").Value;
            activeLeague = League.CreateManually(activeSport.Id, "Premier League", "England").Value;
            deletedLeague = League.CreateManually(activeSport.Id, "Championship", "England").Value;
            deletedVenue.Delete();
            deletedSport.Delete();
            deletedLeague.Delete();

            db.AddRange(activeVenue, deletedVenue, activeSport, deletedSport, activeLeague, deletedLeague);
            await db.SaveChangesAsync();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var resolver = scope.ServiceProvider.GetRequiredService<IExternalProviderIdResolver>();
            var sportRepository = scope.ServiceProvider.GetRequiredService<ISportRepository>();

            (await resolver.ResolveVenuesAsync(TestProviders.Key("provider"), ["venue-1", "venue-2", "venue-3"]))
                .Where(entry => !entry.Value.IsDeleted)
                .Select(entry => entry.Value.Id)
                .Should().Equal(activeVenue.Id);
            (await sportRepository.GetDeletedIdsAsync([activeSport.Id, deletedSport.Id]))
                .Should().Equal(deletedSport.Id);
            (await scope.ServiceProvider.GetRequiredService<ILeagueRepository>()
                    .GetDeletedIdsAsync([activeLeague.Id, deletedLeague.Id]))
                .Should().Equal(deletedLeague.Id);
        }
    }

    [Fact]
    public async Task DeletedExternalProviderIndexes_ShouldExistWithDeletedRowsFilter()
    {
        await using var provider = await SqlServerTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Indexes");
        await using var connection = new SqlConnection(SqlServerTestDatabase.CreateConnectionString($"{DatabaseName}_Indexes"));
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT i.name, i.filter_definition
            FROM sys.indexes AS i
            WHERE i.name IN (N'IX_fixtures_ExternalProvider_Deleted', N'IX_venues_ExternalProvider_Deleted')
            ORDER BY i.name
            """;

        var indexes = new List<(string Name, string Filter)>();
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
                indexes.Add((reader.GetString(0), reader.GetString(1)));
        }

        indexes.Select(index => index.Name).Should().Equal(
            "IX_fixtures_ExternalProvider_Deleted",
            "IX_venues_ExternalProvider_Deleted");
        indexes.Should().OnlyContain(index => index.Filter.Contains("[IsDeleted]=(1)"));
    }

    [Fact]
    public async Task SyncFixturesBatch_ShouldRunChunksUnderLeagueLockAndSkipDeletedFixtures()
    {
        await using var provider = await SqlServerTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Sync");

        LeagueId leagueId;
        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var sport = Sport.Create("Football").Value;
            var league = League.CreateFromProvider(sport.Id, "Premier League", "England", TestProviders.Ref("league-1", "provider")).Value;
            league.ClearDomainEvents();
            leagueId = league.Id;
            db.AddRange(sport, league);
            await db.SaveChangesAsync();
        }

        var startDate = DateTimeOffset.UtcNow.AddDays(2);
        SyncFixturesBatchCommand CreateBatch() => new(
            leagueId,
            [
                new ExternalProviderFixtureDto(TestProviders.Key("provider"), "fixture-1", "A vs B", "2025-2026", startDate, FixtureStatus.Scheduled, null),
                new ExternalProviderFixtureDto(TestProviders.Key("provider"), "fixture-2", "C vs D", "2025-2026", startDate, FixtureStatus.Scheduled, null)
            ]);

        await using (var scope = provider.CreateAsyncScope())
        {
            var result = await scope.ServiceProvider.GetRequiredService<ISender>().Send(CreateBatch());

            result.IsSuccess.Should().BeTrue();
            result.Value.Inserted.Should().Be(2);
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var fixture = await db.Fixtures.SingleAsync(f => f.ExternalProviderId == "fixture-1");
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();

            (await sender.Send(new DeleteFixtureCommand(fixture.Id))).IsSuccess.Should().BeTrue();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var result = await scope.ServiceProvider.GetRequiredService<ISender>().Send(CreateBatch());

            result.IsSuccess.Should().BeTrue();
            result.Value.Inserted.Should().Be(0);
            result.Value.Updated.Should().Be(1);
            result.Value.Skipped.Should().Be(1);
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            (await db.Fixtures.IncludeSoftDeleted().CountAsync(f => f.ExternalProviderId == "fixture-1")).Should().Be(1);
        }
    }

    [Fact]
    public async Task SyncLookups_ShouldReturnSoftDeletedProviderIdsAndSeasonNames()
    {
        await using var provider = await SqlServerTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_Lookups");

        League league;

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var sport = Sport.Create("Football").Value;
            league = League.CreateManually(sport.Id, "Premier League", "England").Value;
            var deletedSeason = Season.Create(league.Id, "2024/25").Value;
            var activeSeason = Season.Create(league.Id, "2025/26").Value;
            var deletedVenue = Venue.CreateFromProvider("Old", TestProviders.Ref("venue-1", "provider")).Value;
            var activeVenue = Venue.CreateFromProvider("New", TestProviders.Ref("venue-2", "provider")).Value;
            var startDate = DateTimeOffset.UtcNow.AddDays(1);
            var deletedFixture = Fixture.CreateFromProvider(sport.Id, league.Id, null, "A vs B", startDate, TestProviders.Ref("fixture-1", "provider")).Value;
            var activeFixture = Fixture.CreateFromProvider(sport.Id, league.Id, null, "C vs D", startDate, TestProviders.Ref("fixture-2", "provider")).Value;

            deletedSeason.Delete();
            deletedVenue.Delete();
            deletedFixture.Delete();

            db.AddRange(sport, league, deletedSeason, activeSeason, deletedVenue, activeVenue, deletedFixture, activeFixture);
            await db.SaveChangesAsync();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var resolver = scope.ServiceProvider.GetRequiredService<IExternalProviderIdResolver>();
            var seasonRepository = scope.ServiceProvider.GetRequiredService<ISeasonRepository>();

            (await resolver.ResolveFixturesAsync(TestProviders.Key("provider"), ["fixture-1", "fixture-2", "fixture-3"]))
                .Where(entry => entry.Value.IsDeleted)
                .Select(entry => entry.Key)
                .Should().BeEquivalentTo(["fixture-1"]);
            (await resolver.ResolveVenuesAsync(TestProviders.Key("provider"), ["venue-1", "venue-2"]))
                .Where(entry => entry.Value.IsDeleted)
                .Select(entry => entry.Key)
                .Should().BeEquivalentTo(["venue-1"]);
            (await seasonRepository.GetDeletedNamesByLeagueIdAsync(league.Id))
                .Should().BeEquivalentTo(["2024/25"]);
        }
    }

    /// <summary>
    /// Creates two leagues of one sport and returns their ids ordered the way the lock acquires them.
    /// </summary>
    private static async Task<(LeagueId First, LeagueId Second)> CreateTwoLeaguesAsync(ServiceProvider provider)
    {
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
        var sport = Sport.Create("Football").Value;
        var leagueA = League.CreateManually(sport.Id, "Premier League", "England").Value;
        var leagueB = League.CreateManually(sport.Id, "Championship", "England").Value;
        db.AddRange(sport, leagueA, leagueB);
        await db.SaveChangesAsync();

        var ordered = new[] { leagueA.Id, leagueB.Id }.OrderBy(id => id.Value).ToArray();
        return (ordered[0], ordered[1]);
    }

    private static Task<ServiceProvider> CreateProviderWithShortLockTimeoutAsync(string databaseName) =>
        SqlServerTestDatabase.CreateInitializedProviderAsync(
            databaseName,
            new Dictionary<string, string?>
            {
                ["CatalogLock:AdminCommandTimeoutMilliseconds"] = "500",
                ["CatalogLock:SynchronizationTimeoutMilliseconds"] = "500"
            });

    /// <summary>
    /// Holds a catalog lock in an open transaction on another scope until disposed, simulating a concurrent operation.
    /// </summary>
    private sealed class LockHolder : IAsyncDisposable
    {
        private readonly TaskCompletionSource _release = new();
        private Task _holder = Task.CompletedTask;

        public static async Task<LockHolder> StartAsync(
            ServiceProvider provider,
            Func<ICatalogLock, CancellationToken, Task<Result>> acquire)
        {
            var holder = new LockHolder();
            var lockHeld = new TaskCompletionSource<Result>();

            holder._holder = Task.Run(async () =>
            {
                await using var scope = provider.CreateAsyncScope();
                var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                var catalogLock = scope.ServiceProvider.GetRequiredService<ICatalogLock>();

                await unitOfWork.ExecuteInTransactionAsync(
                    async ct =>
                    {
                        var acquired = await acquire(catalogLock, ct);
                        lockHeld.SetResult(acquired);
                        await holder._release.Task;
                        return acquired;
                    },
                    _ => false);
            });

            (await lockHeld.Task).IsSuccess.Should().BeTrue();
            return holder;
        }

        public async ValueTask DisposeAsync()
        {
            _release.TrySetResult();
            await _holder;
        }
    }
}
