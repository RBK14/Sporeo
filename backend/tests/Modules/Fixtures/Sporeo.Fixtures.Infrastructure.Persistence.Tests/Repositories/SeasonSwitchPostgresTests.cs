// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatch;
using Sporeo.Fixtures.Application.Seasons.Commands.SetCurrentSeason;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

[Collection(FixturesPostgresCollection.Name)]
public sealed class SeasonSwitchPostgresTests
{
    private const string DatabaseName = "SporeoFixturesSeasonSwitchTests";
    private const string ProviderName = "provider";
    private const string ExternalLeagueId = "league-1";

    // The unique filtered index allows one current season per league, and EF orders the two updates by key,
    // not by the order in which the seasons were changed. Both key orders are covered, so one case always
    // produces the update order that violates the index unless the released season is persisted first.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Sync_WhenLeagueMovesToNextSeason_ShouldSwitchCurrentSeasonWithoutIndexViolation(
        bool nextSeasonHasLowerId)
    {
        var sport = Sport.Create("Football", TestProviders.Ref("sport-1", ProviderName)).Value;
        var league = League.CreateFromProvider(sport.Id, "Premier League", "England", TestProviders.Ref(ExternalLeagueId, ProviderName)).Value;
        league.ClearDomainEvents();

        var seasons = new[] { Season.Create(league.Id, "first").Value, Season.Create(league.Id, "second").Value }
            .OrderBy(season => season.Id.Value)
            .ToArray();
        var nextSeason = nextSeasonHasLowerId ? seasons[0] : seasons[1];
        var previousSeason = nextSeasonHasLowerId ? seasons[1] : seasons[0];
        previousSeason.MarkAsCurrent();

        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync(
            $"{DatabaseName}_{(nextSeasonHasLowerId ? "Lower" : "Higher")}");

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            db.AddRange(sport, league, previousSeason, nextSeason);
            await db.SaveChangesAsync();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();

            // The first upcoming fixture belongs to the next season, so synchronization makes it the current one.
            var result = await sender.Send(new SyncFixturesBatchCommand(
                league.Id,
                [
                    new ExternalProviderFixtureDto(
                        TestProviders.Key(ProviderName),
                        "fixture-1",
                        "Home vs Away",
                        nextSeason.Name,
                        DateTimeOffset.UtcNow.AddDays(7),
                        FixtureStatus.Scheduled,
                        Venue: null)
                ]));

            result.IsSuccess.Should().BeTrue(result.IsFailure ? result.Error.Code : string.Empty);
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var currentSeasonIds = await db.Seasons
                .AsNoTracking()
                .Where(season => season.LeagueId == league.Id && season.IsCurrent)
                .Select(season => season.Id)
                .ToListAsync();

            currentSeasonIds.Should().ContainSingle().Which.Should().Be(nextSeason.Id);
        }
    }

    // Same index risk as above, for the admin command that switches the current season.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SetCurrentSeason_WhenAnotherSeasonIsCurrent_ShouldSwitchCurrentSeasonWithoutIndexViolation(
        bool nextSeasonHasLowerId)
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync(
            $"{DatabaseName}_Admin{(nextSeasonHasLowerId ? "Lower" : "Higher")}");

        var sport = Sport.Create("Football", TestProviders.Ref("sport-1", ProviderName)).Value;
        var league = League.CreateFromProvider(sport.Id, "Premier League", "England", TestProviders.Ref(ExternalLeagueId, ProviderName)).Value;
        league.ClearDomainEvents();

        var seasons = new[] { Season.Create(league.Id, "first").Value, Season.Create(league.Id, "second").Value }
            .OrderBy(season => season.Id.Value)
            .ToArray();
        var nextSeason = nextSeasonHasLowerId ? seasons[0] : seasons[1];
        var previousSeason = nextSeasonHasLowerId ? seasons[1] : seasons[0];
        previousSeason.MarkAsCurrent();

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            db.AddRange(sport, league, previousSeason, nextSeason);
            await db.SaveChangesAsync();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var sender = scope.ServiceProvider.GetRequiredService<ISender>();

            var result = await sender.Send(new SetCurrentSeasonCommand(nextSeason.Id));

            result.IsSuccess.Should().BeTrue(result.IsFailure ? result.Error.Code : string.Empty);
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            var currentSeasonIds = await db.Seasons
                .AsNoTracking()
                .Where(season => season.LeagueId == league.Id && season.IsCurrent)
                .Select(season => season.Id)
                .ToListAsync();

            currentSeasonIds.Should().ContainSingle().Which.Should().Be(nextSeason.Id);
        }
    }

    [Fact]
    public async Task GetLeagueIdIncludingDeleted_ShouldResolveDeletedSeasonsAndReturnNullForUnknownOnes()
    {
        await using var provider = await FixturesPostgresTestDatabase.CreateInitializedProviderAsync($"{DatabaseName}_LeagueId");

        var sport = Sport.Create("Football", TestProviders.Ref("sport-1", ProviderName)).Value;
        var league = League.CreateFromProvider(sport.Id, "Premier League", "England", TestProviders.Ref(ExternalLeagueId, ProviderName)).Value;
        league.ClearDomainEvents();
        var deletedSeason = Season.Create(league.Id, "deleted").Value;
        deletedSeason.Delete();

        await using (var scope = provider.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FixturesDbContext>();
            db.AddRange(sport, league, deletedSeason);
            await db.SaveChangesAsync();
        }

        await using (var scope = provider.CreateAsyncScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<ISeasonRepository>();

            (await repository.GetLeagueIdIncludingDeletedAsync(deletedSeason.Id)).Should().Be(league.Id);
            (await repository.GetLeagueIdIncludingDeletedAsync(SeasonId.New())).Should().BeNull();
        }
    }
}
