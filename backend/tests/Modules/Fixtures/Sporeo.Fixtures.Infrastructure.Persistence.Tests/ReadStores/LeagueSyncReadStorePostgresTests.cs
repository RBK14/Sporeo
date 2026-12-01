// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Leagues.ReadModels;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

[Collection(FixturesPostgresCollection.Name)]
public sealed class LeagueSyncReadStorePostgresTests
{
    private const string DatabaseName = "SporeoFixturesLeagueSyncReadStoreTests";
    private const string Provider = "test-provider";

    [Fact]
    public async Task SyncLookups_ShouldExposeInternalLeagueIdsAndProviderIdentityOnlyToTheGateway()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync(DatabaseName);

        var sport = Sport.Create("Football").Value;
        var withSeason = League.CreateFromProvider(sport.Id, "Premier League", "England", TestProviders.Ref("4328", Provider)).Value;
        var withoutSeason = League.CreateFromProvider(sport.Id, "Championship", "England", TestProviders.Ref("4329", Provider)).Value;
        var notMonitored = League.CreateFromProvider(sport.Id, "League One", "England", TestProviders.Ref("4396", Provider), isMonitored: false).Value;
        var deleted = League.CreateFromProvider(sport.Id, "League Two", "England", TestProviders.Ref("4397", Provider)).Value;
        deleted.Delete();
        var manual = League.CreateManually(sport.Id, "Local Cup", "Poland").Value;

        var currentSeason = Season.Create(withSeason.Id, "2025-2026").Value;
        currentSeason.MarkAsCurrent();
        var previousSeason = Season.Create(withSeason.Id, "2024-2025").Value;

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            foreach (var league in new[] { withSeason, withoutSeason, notMonitored, deleted, manual })
                league.ClearDomainEvents();

            db.AddRange(sport, withSeason, withoutSeason, notMonitored, deleted, manual, currentSeason, previousSeason);
            await db.SaveChangesAsync();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var readStore = scope.ServiceProvider.GetRequiredService<ILeagueReadStore>();

            // The database is seeded with other leagues; only the ones created here are asserted.
            var ownLeagueIds = new[] { withSeason.Id, withoutSeason.Id, notMonitored.Id, deleted.Id, manual.Id };

            (await readStore.GetMonitoredLeaguesForSyncAsync())
                .Where(league => ownLeagueIds.Contains(league.LeagueId))
                .Should().BeEquivalentTo(
                [
                    new MonitoredLeagueForSyncReadModel(withSeason.Id),
                    new MonitoredLeagueForSyncReadModel(withoutSeason.Id)
                ]);

            (await readStore.GetMonitoredLeaguesWithCurrentSeasonAsync())
                .Where(league => ownLeagueIds.Contains(league.LeagueId))
                .Should().Equal(new LeagueWithCurrentSeasonReadModel(withSeason.Id, "2025-2026"));

            (await readStore.GetLeagueExternalProviderDataAsync(withSeason.Id))
                .Should().Be(new LeagueExternalProviderDataReadModel(Provider, "4328"));
            (await readStore.GetLeagueExternalProviderDataAsync(withoutSeason.Id))
                .Should().Be(new LeagueExternalProviderDataReadModel(Provider, "4329"));
            (await readStore.GetLeagueExternalProviderDataAsync(manual.Id))
                .Should().Be(new LeagueExternalProviderDataReadModel(null, null));
            (await readStore.GetLeagueExternalProviderDataAsync(deleted.Id)).Should().BeNull();
            (await readStore.GetLeagueExternalProviderDataAsync(LeagueId.New())).Should().BeNull();
        }
    }
}
