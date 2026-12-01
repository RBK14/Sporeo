// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.E2E.Tests.Clients;
using Sporeo.Fixtures.Contracts.Fixtures.Responses;

namespace Sporeo.E2E.Tests.Infrastructure;

/// <summary>
/// The base of the tests of the synchronization: each test takes leagues of its own from the stubs, monitors them
/// and stops monitoring them afterwards, so the later runs of the sync in other tests leave them out.
/// </summary>
/// <remarks>
/// The worker logs the end of each step for a league, with the id of the league, and the tests wait for that line:
/// it also marks a run that changed nothing, e.g. one that skipped a fixture edited by hand.
/// </remarks>
public abstract class SyncTest(E2EEnvironment environment) : E2ETest(environment)
{
    // "E2E League 01" – "30" of the stubs; each test of a run takes the next ones.
    private const int LeaguesInStubs = 30;
    private static int _lastLeague;

    private readonly List<Guid> _monitoredLeagues = [];

    /// <summary>A league of the stubs no other test of the run uses.</summary>
    protected ProviderLeague TakeLeague()
    {
        var number = Interlocked.Increment(ref _lastLeague);
        if (number > LeaguesInStubs)
            throw new InvalidOperationException(
                $"The stubs list {LeaguesInStubs} leagues for the tests; add more to all_leagues.json.");

        return new ProviderLeague(Stubs, number);
    }

    /// <summary>
    /// Monitors the league, which starts its initial sync (UC-05, UC-08 1a), and waits until the sync has stored the
    /// fixtures the stubs answer with. Without fixtures there is nothing to wait for.
    /// </summary>
    protected async Task<Guid> MonitorAsync(ProviderLeague league, bool expectFixtures = true)
    {
        var mark = WorkerLogs.Mark();
        var leagueId = await Admin.MonitorAsync(league.ProviderId);
        _monitoredLeagues.Add(leagueId);

        if (expectFixtures)
            await WaitForBatchAsync(leagueId, mark);
        else
            await Eventually.Until(
                () => Stubs.CountRequestsAsync(league.NextEvents),
                count => count > 0,
                $"the initial sync asked for the events of {league.Name}");

        return leagueId;
    }

    /// <summary>Waits until a run of the sync after the mark has stored a batch of the league.</summary>
    protected Task WaitForBatchAsync(Guid leagueId, int mark, TimeSpan? timeout = null) =>
        WorkerLogs.WaitForAsync($"Fixture batch sync of league {leagueId}", mark, timeout);

    /// <summary>The fixture the provider lists under the id; fails when the sync has not stored it.</summary>
    protected async Task<AdminFixtureDetailsResponse> FixtureAsync(string providerId) =>
        await Admin.FindFixtureAsync(providerId)
        ?? throw new InvalidOperationException($"No fixture with the provider id {providerId}.");

    /// <summary>A provider id of an event no other test or run uses.</summary>
    protected static string NewEventId() => Random.Shared.NextInt64(100_000_000, 999_999_999).ToString();

    public override async Task DisposeAsync()
    {
        foreach (var leagueId in _monitoredLeagues)
            await Admin.StopMonitoringAsync(leagueId);

        await base.DisposeAsync();
    }
}
