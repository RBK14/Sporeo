// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.E2E.Tests.Clients;
using Sporeo.E2E.Tests.Infrastructure;
using Sporeo.Fixtures.Contracts.Fixtures.Requests;

namespace Sporeo.E2E.Tests.UseCases;

// UC-08 Short-term synchronization of fixtures
// Postcondition: the recent and upcoming fixtures of the monitored leagues match the data of the provider, except the
// records edited by hand, finished and deleted.
//
// The hourly run is fired on demand (WorkerJobs.RunShortTermSyncAsync): the dispatcher fires a sync job for every
// monitored league, the tests check their own league.
public sealed class Uc08ShortTermSyncTests(E2EEnvironment environment) : SyncTest(environment)
{
    private static readonly TimeSpan RateLimitRetryAfter = TimeSpan.FromSeconds(1);

    [Fact]
    public async Task Main_scenario_the_hourly_run_maps_the_events_of_the_provider_and_geocodes_their_new_venues()
    {
        var league = TakeLeague();
        var upcoming = new ProviderEvent(NewEventId(), "E2E Home vs Away", ProviderEvent.InDays(0));
        await league.RespondShortTermAsync(past: [], next: [upcoming]);
        var leagueId = await MonitorAsync(league);

        // An hour later the provider reports the match under way, a result of the last round and new fixtures.
        var venue = new ProviderVenue(NewEventId(), UniqueName("Stadium"));
        var geocoding = new GeocodingStubs(Stubs, venue.Name);
        await geocoding.NominatimFindsAsync(50.0677, 19.9915, "Kraków");
        var finished = new ProviderEvent(NewEventId(), "E2E Last vs Round", ProviderEvent.InDays(-3), "FT", Season: "2025-2026");
        var postponed = new ProviderEvent(NewEventId(), "E2E Postponed vs Match", ProviderEvent.InDays(4), "PST");
        var cancelled = new ProviderEvent(NewEventId(), "E2E Cancelled vs Match", ProviderEvent.InDays(5), "CANC");
        var withVenue = new ProviderEvent(NewEventId(), "E2E Venue vs Match", ProviderEvent.InDays(6), Venue: venue);
        await league.RespondShortTermAsync(
            past: [finished],
            next: [upcoming with { Status = "1H" }, postponed, cancelled, withVenue]);
        var mark = WorkerLogs.Mark();

        await Jobs.RunShortTermSyncAsync();

        await WaitForBatchAsync(leagueId, mark);
        (await FixtureAsync(upcoming.Id)).Status.Should().Be("Live");
        (await FixtureAsync(finished.Id)).Status.Should().Be("Finished");
        (await FixtureAsync(postponed.Id)).Status.Should().Be("Postponed");
        (await FixtureAsync(cancelled.Id)).Status.Should().Be("Cancelled");

        var seasons = (await Admin.GetLeagueAsync(leagueId)).Seasons;
        seasons.Select(s => s.Name).Should().BeEquivalentTo(["2025-2026", ProviderLeague.Season]);
        seasons.Single(s => s.IsCurrent).Name.Should().Be(ProviderLeague.Season, "the next fixture belongs to it");

        var fixture = await FixtureAsync(withVenue.Id);
        fixture.Venue!.Name.Should().Be(venue.Name);
        fixture.StartDate.Should().Be(withVenue.Start);
        var located = await Eventually.Until(
            () => Admin.GetVenueAsync(fixture.Venue.Id),
            v => v.Geocoding.Status == "Resolved",
            "the new venue of the provider is geocoded (UC-10)");
        located.ExternalProvider!.Id.Should().Be(venue.Id);
    }

    [Fact]
    public async Task Alternative_1a_a_league_the_administrator_starts_monitoring_is_synchronized_at_once()
    {
        var league = TakeLeague();
        var past = new ProviderEvent(NewEventId(), "E2E Past vs Match", ProviderEvent.InDays(-2), "FT");
        var next = new ProviderEvent(NewEventId(), "E2E Next vs Match", ProviderEvent.InDays(2));
        await league.RespondShortTermAsync(past: [past], next: [next]);

        // MonitorAsync waits for the initial sync; no hourly run is fired.
        var leagueId = await MonitorAsync(league);

        (await Admin.GetFixturesAsync(leagueId)).Select(f => f.Name)
            .Should().BeEquivalentTo([past.Name, next.Name]);
        (await Admin.GetLeagueAsync(leagueId)).Seasons.Should().ContainSingle(s => s.IsCurrent);
    }

    [Fact]
    public async Task Records_edited_by_hand_finished_and_deleted_are_left_as_they_are()
    {
        var league = TakeLeague();
        var edited = new ProviderEvent(NewEventId(), "E2E Edited vs Match", ProviderEvent.InDays(2));
        var deleted = new ProviderEvent(NewEventId(), "E2E Deleted vs Match", ProviderEvent.InDays(3));
        var finished = new ProviderEvent(NewEventId(), "E2E Finished vs Match", ProviderEvent.InDays(-1), "FT");
        var control = new ProviderEvent(NewEventId(), "E2E Control vs Match", ProviderEvent.InDays(4));
        await league.RespondShortTermAsync(past: [finished], next: [edited, deleted, control]);
        var leagueId = await MonitorAsync(league);

        var editedFixture = await FixtureAsync(edited.Id);
        await Admin.UpdateFixtureAsync(editedFixture.Id, new UpdateFixtureMetadataRequest(
            "E2E Edited by the administrator", editedFixture.StartDate, editedFixture.Venue?.Id));
        await Admin.DeleteFixtureAsync((await FixtureAsync(deleted.Id)).Id);

        // The provider renames every event.
        await league.RespondShortTermAsync(
            past: [finished with { Name = "E2E Finished renamed" }],
            next: [edited with { Name = "E2E Edited renamed" }, deleted with { Name = "E2E Deleted renamed" },
                control with { Name = "E2E Control renamed" }]);
        var mark = WorkerLogs.Mark();

        await Jobs.RunShortTermSyncAsync();

        await WaitForBatchAsync(leagueId, mark);
        (await FixtureAsync(control.Id)).Name.Should().Be("E2E Control renamed", "the run did apply the provider data");
        (await FixtureAsync(edited.Id)).Name.Should().Be("E2E Edited by the administrator");
        (await FixtureAsync(finished.Id)).Name.Should().Be(finished.Name);
        (await Admin.FindFixtureAsync(deleted.Id)).Should().BeNull("a deleted fixture is not created again");
    }

    [Theory]
    [InlineData(429)]
    [InlineData(503)]
    public async Task Alternative_3a_a_rate_limit_or_a_transient_error_of_the_provider_is_retried(int status)
    {
        var league = TakeLeague();
        var next = new ProviderEvent(NewEventId(), "E2E Retried vs Match", ProviderEvent.InDays(2));
        await Stubs.RespondAsync(league.PastEvents, league.Body([]));
        await Stubs.FailOnceThenRespondAsync(league.NextEvents, status, league.Body([next]), RateLimitRetryAfter);

        var leagueId = await MonitorAsync(league);

        (await Admin.GetFixturesAsync(leagueId)).Should().ContainSingle(f => f.Name == next.Name);
        (await Stubs.CountRequestsAsync(league.NextEvents)).Should().Be(2, "the failed request was sent again");
    }

    [Fact]
    public async Task Alternative_3b_a_lasting_block_of_the_provider_fails_the_job_and_the_next_run_catches_up()
    {
        var league = TakeLeague();
        var next = new ProviderEvent(NewEventId(), "E2E Blocked vs Match", ProviderEvent.InDays(2));
        await league.RespondShortTermAsync(past: [], next: [next]);
        var leagueId = await MonitorAsync(league);

        // The provider renames the event, but blocks every request of the next run.
        await league.RespondShortTermAsync(past: [], next: [next with { Name = "E2E Blocked renamed" }]);
        var block = await Stubs.FailAsync(league.NextEvents, 429, RateLimitRetryAfter);
        var mark = WorkerLogs.Mark();

        await Jobs.RunShortTermSyncAsync();

        await WorkerLogs.WaitForAsync($"Fetching fixtures of league {leagueId} failed", mark);
        (await FixtureAsync(next.Id)).Name.Should().Be(next.Name);

        // The block is over: the next run synchronizes the league.
        await Stubs.RemoveMappingAsync(block);
        mark = WorkerLogs.Mark();

        await Jobs.RunShortTermSyncAsync();

        await WaitForBatchAsync(leagueId, mark);
        (await FixtureAsync(next.Id)).Name.Should().Be("E2E Blocked renamed");
    }

    [Fact]
    public async Task Alternative_6c_an_invalid_record_or_a_forbidden_status_change_is_set_aside_and_the_rest_saved()
    {
        var league = TakeLeague();
        var live = new ProviderEvent(NewEventId(), "E2E Live vs Match", ProviderEvent.InDays(0), "1H");
        var valid = new ProviderEvent(NewEventId(), "E2E Valid vs Match", ProviderEvent.InDays(2));
        await league.RespondShortTermAsync(past: [], next: [live, valid]);
        var leagueId = await MonitorAsync(league);

        // A match under way cannot become scheduled again, and a record without a usable date cannot be stored.
        var invalid = new ProviderEvent(NewEventId(), "E2E Invalid vs Match", ProviderEvent.InDays(3)) { Timestamp = "not a date" };
        await league.RespondShortTermAsync(
            past: [],
            next: [live with { Status = "NS", Name = "E2E Live renamed" }, valid with { Name = "E2E Valid renamed" }, invalid]);
        var mark = WorkerLogs.Mark();

        await Jobs.RunShortTermSyncAsync();

        await WorkerLogs.WaitForAsync($"Fixture batch sync of league {leagueId} completed with partial success", mark);
        var stillLive = await FixtureAsync(live.Id);
        stillLive.Status.Should().Be("Live");
        stillLive.Name.Should().Be(live.Name);
        (await FixtureAsync(valid.Id)).Name.Should().Be("E2E Valid renamed");
        (await Admin.FindFixtureAsync(invalid.Id)).Should().BeNull();
    }
}
