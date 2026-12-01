// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using FluentAssertions;
using Sporeo.E2E.Tests.Clients;
using Sporeo.E2E.Tests.Infrastructure;

namespace Sporeo.E2E.Tests.UseCases;

// UC-09 Long-term synchronization of fixtures
// Postcondition: the fixtures of the current seasons of the monitored leagues match the data of the provider, except
// the records edited by hand, finished and deleted.
//
// The nightly run is fired on demand (WorkerJobs.RunLongTermSyncAsync). It goes through every monitored league with a
// current season, the English Premier League of the stubs included, in no set order.
public sealed class Uc09LongTermSyncTests(E2EEnvironment environment) : SyncTest(environment)
{
    private static JsonObject AnySeason => ProviderStubs.Get(ProviderStubs.TheSportsDb("eventsseason.php"));

    [Fact]
    public async Task Main_scenario_the_nightly_run_stores_the_fixtures_of_the_whole_current_season()
    {
        var (league, leagueId, next) = await MonitorLeagueWithSeasonAsync();

        // The season holds a fixture beyond the reach of the short-term sync.
        var later = new ProviderEvent(NewEventId(), "E2E Later vs Match", ProviderEvent.InDays(20));
        await league.RespondSeasonAsync([next, later]);
        var mark = WorkerLogs.Mark();

        await Jobs.RunLongTermSyncAsync();

        await WaitForBatchAsync(leagueId, mark);
        var fixture = await FixtureAsync(later.Id);
        fixture.StartDate.Should().Be(later.Start);
        fixture.Season!.Name.Should().Be(ProviderLeague.Season);
        (await Stubs.CountRequestsAsync(league.SeasonEvents())).Should().Be(1);
    }

    [Fact]
    public async Task Alternative_2a_a_league_without_a_current_season_is_left_out()
    {
        // The provider has no events for this league, so its initial sync creates no season.
        var withoutSeason = TakeLeague();
        var withoutSeasonId = await MonitorAsync(withoutSeason, expectFixtures: false);
        (await Admin.GetLeagueAsync(withoutSeasonId)).Seasons.Should().BeEmpty();

        var (withSeason, withSeasonId, next) = await MonitorLeagueWithSeasonAsync();
        await withSeason.RespondSeasonAsync([next]);
        var mark = WorkerLogs.Mark();

        await Jobs.RunLongTermSyncAsync();

        // The other league proves the run went through the monitored leagues.
        await WaitForBatchAsync(withSeasonId, mark);
        (await RequestedLeaguesAsync()).Should().Contain(withSeason.ProviderId).And.NotContain(withoutSeason.ProviderId);
    }

    [Fact]
    public async Task Alternative_3a_a_league_that_fails_is_skipped_the_others_are_processed_and_the_run_is_marked_failed()
    {
        var (failing, failingId, _) = await MonitorLeagueWithSeasonAsync();
        var (working, workingId, next) = await MonitorLeagueWithSeasonAsync();
        await Stubs.FailAsync(failing.SeasonEvents(), 500);
        var later = new ProviderEvent(NewEventId(), "E2E Later vs Match", ProviderEvent.InDays(20));
        await working.RespondSeasonAsync([next, later]);
        var mark = WorkerLogs.Mark();

        await Jobs.RunLongTermSyncAsync();

        // The client retries the 5xx a few times before the league is given up.
        await WorkerLogs.WaitForAsync($"Failed to fetch long term fixtures for league {failingId}", mark, TimeSpan.FromSeconds(60));
        await WaitForBatchAsync(workingId, mark, TimeSpan.FromSeconds(60));
        await WorkerLogs.WaitForAsync("LongTermSyncJob completed with one or more league failures", mark);
        (await FixtureAsync(later.Id)).Name.Should().Be(later.Name);
    }

    [Fact]
    public async Task Alternative_3b_a_lasting_block_of_the_provider_stops_the_whole_run()
    {
        await MonitorLeagueWithSeasonAsync();
        await MonitorLeagueWithSeasonAsync();

        // Every season request is rate limited, past the retries of the client.
        await Stubs.FailAsync(AnySeason, 429, TimeSpan.FromSeconds(1));
        var mark = WorkerLogs.Mark();

        await Jobs.RunLongTermSyncAsync();

        await WorkerLogs.WaitForAsync("Long-term sync aborted after lasting TheSportsDB rate limit", mark, TimeSpan.FromSeconds(60));
        (await RequestedLeaguesAsync()).Distinct().Should().ContainSingle(
            "the run stops at the first blocked league; at least three monitored leagues have a current season");
    }

    // A monitored league whose next fixture gives it a current season, as the long-term sync requires.
    private async Task<(ProviderLeague League, Guid LeagueId, ProviderEvent Next)> MonitorLeagueWithSeasonAsync()
    {
        var league = TakeLeague();
        var next = new ProviderEvent(NewEventId(), "E2E Next vs Match", ProviderEvent.InDays(2));
        await league.RespondShortTermAsync(past: [], next: [next]);
        var leagueId = await MonitorAsync(league);

        (await Admin.GetLeagueAsync(leagueId)).Seasons.Should().ContainSingle(s => s.IsCurrent && s.Name == ProviderLeague.Season);
        return (league, leagueId, next);
    }

    // The provider ids of the leagues whose season the run asked for, one entry per request.
    private async Task<IReadOnlyList<string>> RequestedLeaguesAsync() =>
        (await Stubs.FindRequestsAsync(AnySeason))
        .Select(url => Regex.Match(url, @"[?&]id=(\d+)").Groups[1].Value)
        .ToList();
}
