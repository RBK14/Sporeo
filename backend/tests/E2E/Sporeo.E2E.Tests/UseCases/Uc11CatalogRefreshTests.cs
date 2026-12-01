// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text.Json.Nodes;
using FluentAssertions;
using Sporeo.E2E.Tests.Clients;
using Sporeo.E2E.Tests.Infrastructure;

namespace Sporeo.E2E.Tests.UseCases;

// UC-11 Refresh of the provider catalog
// Postcondition: the catalog of sports and leagues of the provider is current and available to the administrator.
//
// A skipped or failed refresh changes nothing the API shows, so those tests wait for the line the worker logs at the
// end of the job (CatalogRefreshJob) before they check that the provider was not asked or the catalog was kept.
public sealed class Uc11CatalogRefreshTests(E2EEnvironment environment) : E2ETest(environment)
{
    private static readonly JsonObject AllSports = ProviderStubs.Get(ProviderStubs.TheSportsDb("all_sports.php"));
    private static readonly JsonObject AllLeagues = ProviderStubs.Get(ProviderStubs.TheSportsDb("all_leagues.php"));

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();

        // The worker caches the catalog when it starts, so it is there before every test.
        await Eventually.Until(Admin.GetCatalogAsync, sports => sports.Count > 0, "the worker cached the catalog on start");
    }

    [Fact]
    public async Task Main_scenario_the_scheduled_refresh_replaces_the_catalog_with_the_current_one_of_the_provider()
    {
        // The provider now lists one more league.
        var leagues = await Stubs.GetJsonAsync(ProviderStubs.TheSportsDbUrl("all_leagues.php"));
        leagues["leagues"]!.AsArray().Add(new JsonObject
        {
            ["idLeague"] = "990001",
            ["strLeague"] = "E2E Catalog League",
            ["strSport"] = "Soccer"
        });
        await Stubs.RespondAsync(AllLeagues, leagues);
        await Stubs.ClearJournalAsync();

        await Jobs.RefreshCatalogAsync();

        var catalog = await Eventually.Until(
            Admin.GetCatalogAsync,
            sports => sports.Any(sport => sport.Leagues.Any(league => league.ProviderId == "990001")),
            "the refreshed catalog lists the new league");

        catalog.Single(sport => sport.Name == "Soccer").Leagues
            .Should().ContainSingle(league => league.ProviderId == "990001")
            .Which.Name.Should().Be("E2E Catalog League");
        (await Stubs.CountRequestsAsync(AllSports)).Should().Be(1);
        (await Stubs.CountRequestsAsync(AllLeagues)).Should().Be(1);
    }

    [Fact]
    public async Task Alternative_1a_on_start_the_refresh_is_skipped_when_the_catalog_is_already_cached()
    {
        var mark = WorkerLogs.Mark();

        await Environment.RestartWorkerAsync();

        await WorkerLogs.WaitForAsync("Catalog refresh (IfEmpty) skipped.", mark, TimeSpan.FromSeconds(90));
        (await Stubs.CountRequestsAsync(AllSports)).Should().Be(0);
        (await Stubs.CountRequestsAsync(AllLeagues)).Should().Be(0);
    }

    [Fact]
    public async Task Alternative_1b_a_refresh_requested_shortly_after_the_previous_call_to_the_provider_is_skipped()
    {
        var mark = WorkerLogs.Mark();
        await Jobs.RefreshCatalogAsync();
        await WorkerLogs.WaitForAsync("Catalog refresh (Scheduled) finished.", mark);
        await Stubs.ClearJournalAsync();

        mark = WorkerLogs.Mark();
        await Admin.RefreshCatalogAsync();

        await WorkerLogs.WaitForAsync("Catalog refresh (Manual) skipped.", mark);
        (await Stubs.CountRequestsAsync(AllSports)).Should().Be(0);
        (await Stubs.CountRequestsAsync(AllLeagues)).Should().Be(0);
    }

    [Fact]
    public async Task Alternative_2a_a_provider_error_keeps_the_previous_catalog()
    {
        var before = await Admin.GetCatalogAsync();
        await Stubs.FailAsync(AllSports, 500);
        var mark = WorkerLogs.Mark();

        await Jobs.RefreshCatalogAsync();

        // The client retries the 5xx a few times before the job gives up.
        await WorkerLogs.WaitForAsync("Catalog refresh (Scheduled) failed", mark, TimeSpan.FromSeconds(60));
        (await Stubs.CountRequestsAsync(AllSports)).Should().BeGreaterThan(1, "a 5xx is retried");
        (await Admin.GetCatalogAsync()).Should().BeEquivalentTo(before, options => options.WithStrictOrdering());
    }
}
