// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Globalization;
using System.Text.Json.Nodes;

namespace Sporeo.E2E.Tests.Clients;

/// <summary>
/// One of the leagues the stubs list for the end-to-end tests ("E2E League 01" – "30" in all_leagues.json), each used
/// by one test only: the test decides what TheSportsDB answers for it.
/// </summary>
/// <remarks>
/// The short-term sync asks for the past and the next events of the league, the long-term sync for all the events of
/// its current season. Without an answer of the test the recorded fallback applies: no events.
/// </remarks>
public sealed class ProviderLeague(ProviderStubs stubs, int number)
{
    /// <summary>The season of the events, unless a test names another one.</summary>
    public const string Season = "2026-2027";

    /// <summary>The id of the league at TheSportsDB.</summary>
    public string ProviderId { get; } = (990100 + number).ToString(CultureInfo.InvariantCulture);

    /// <summary>The name the stubs give the league.</summary>
    public string Name { get; } = $"E2E League {number:00}";

    /// <summary>The requests for the past events of the league.</summary>
    public JsonObject PastEvents => Events("eventspastleague.php");

    /// <summary>The requests for the next events of the league.</summary>
    public JsonObject NextEvents => Events("eventsnextleague.php");

    /// <summary>The requests for the events of a season of the league.</summary>
    public JsonObject SeasonEvents(string season = Season) =>
        ProviderStubs.Get(
            ProviderStubs.TheSportsDb("eventsseason.php"),
            ("id", ProviderStubs.EqualTo(ProviderId)),
            ("s", ProviderStubs.EqualTo(season)));

    /// <summary>
    /// What the short-term sync gets: the past and the next events of the league.
    /// </summary>
    public async Task RespondShortTermAsync(IEnumerable<ProviderEvent> past, IEnumerable<ProviderEvent> next)
    {
        await stubs.RespondAsync(PastEvents, Body(past));
        await stubs.RespondAsync(NextEvents, Body(next));
    }

    /// <summary>What the long-term sync gets: all the events of the season.</summary>
    public Task RespondSeasonAsync(IEnumerable<ProviderEvent> events, string season = Season) =>
        stubs.RespondAsync(SeasonEvents(season), Body(events));

    /// <summary>The events in the shape of TheSportsDB answers.</summary>
    public JsonObject Body(IEnumerable<ProviderEvent> events)
    {
        var list = events.Select(e => e.ToJson(this)).ToArray<JsonNode?>();
        return new JsonObject { ["events"] = list.Length == 0 ? null : new JsonArray(list) };
    }

    private JsonObject Events(string endpoint) =>
        ProviderStubs.Get(ProviderStubs.TheSportsDb(endpoint), ("id", ProviderStubs.EqualTo(ProviderId)));
}

/// <summary>
/// An event as TheSportsDB lists it, with the fields the sync reads.
/// </summary>
/// <param name="Id">The id of the event at the provider.</param>
/// <param name="Name">The name, e.g. "Home vs Away".</param>
/// <param name="Start">The start, in UTC.</param>
/// <param name="Status">The provider status code, e.g. NS, 1H, FT, PST, CANC.</param>
/// <param name="Venue">The venue, if the provider names one.</param>
/// <param name="Season">The season the event belongs to.</param>
public sealed record ProviderEvent(
    string Id,
    string Name,
    DateTimeOffset Start,
    string Status = "NS",
    ProviderVenue? Venue = null,
    string Season = ProviderLeague.Season)
{
    /// <summary>A start time this many days from now, on a whole minute so it reads back unchanged.</summary>
    public static DateTimeOffset InDays(double days)
    {
        var start = DateTimeOffset.UtcNow.AddDays(days);
        return new DateTimeOffset(start.Year, start.Month, start.Day, start.Hour, start.Minute, 0, TimeSpan.Zero);
    }

    /// <summary>
    /// The timestamp field, or another value in its place (e.g. one that is not a date, for an invalid record).
    /// </summary>
    public string? Timestamp { get; init; } = null;

    internal JsonObject ToJson(ProviderLeague league) => new()
    {
        ["idEvent"] = Id,
        ["strTimestamp"] = Timestamp ?? Start.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture),
        ["strEvent"] = Name,
        ["strSport"] = "Soccer",
        ["idLeague"] = league.ProviderId,
        ["strLeague"] = league.Name,
        ["strSeason"] = Season,
        ["dateEvent"] = Timestamp is null ? Start.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null,
        ["strTime"] = Timestamp is null ? Start.UtcDateTime.ToString("HH:mm:ss", CultureInfo.InvariantCulture) : null,
        ["idVenue"] = Venue?.Id,
        ["strVenue"] = Venue?.Name,
        ["strCountry"] = Venue?.Country,
        ["strStatus"] = Status,
        ["strPostponed"] = "no"
    };
}

/// <summary>A venue as TheSportsDB names it on an event.</summary>
public sealed record ProviderVenue(string Id, string Name, string Country = "Poland");
