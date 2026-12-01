// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Catalogs.Abstractions;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Infrastructure.Integration.Observability;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;
using Sporeo.Fixtures.Application.Common.ExternalProviders;
using Errors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Infrastructure.Integration.Providers.TheSportsDb;

/// <summary>
/// TheSportsDB client facade that maps provider payloads to application DTOs.
/// </summary>
/// <remarks>
/// Thread-safe when resolved through <c>IHttpClientFactory</c>. Concurrent requests are supported,
/// but caller-level concurrency should remain bounded to avoid provider rate limits.
/// </remarks>
internal sealed class TheSportsDbClient(
    TheSportsDbApi api,
    TheSportsDbFixtureMapper fixtureMapper,
    ILogger<TheSportsDbClient> logger) : IExternalProviderClient, IExternalProviderCatalogClient
{
    /// <inheritdoc />
    public ExternalProviderKey ProviderKey => KnownExternalProviders.TheSportsDb.Key;

    public async Task<Result<IReadOnlyList<ExternalProviderFixtureDto>>> FetchShortTermFixturesAsync(
        string providerLeagueId,
        CancellationToken cancellationToken)
    {
        logger.LogInformation("Running short term sync for league {LeagueId}.", providerLeagueId);

        var pastTask = FetchAndMapFixturesAsync("eventspastleague.php", providerLeagueId, seasonId: null, cancellationToken);
        var nextTask = FetchAndMapFixturesAsync("eventsnextleague.php", providerLeagueId, seasonId: null, cancellationToken);

        await Task.WhenAll(pastTask, nextTask);

        var pastResult = await pastTask;
        if (pastResult.IsFailure)
            return pastResult;

        var nextResult = await nextTask;
        if (nextResult.IsFailure)
            return nextResult;

        var combined = pastResult.Value
            .Concat(nextResult.Value)
            .DistinctBy(fixture => fixture.ProviderId)
            .ToList();

        return Result.Success<IReadOnlyList<ExternalProviderFixtureDto>>(combined);
    }

    public async Task<Result<IReadOnlyList<ExternalProviderFixtureDto>>> FetchLongTermFixturesAsync(
        string providerLeagueId,
        string seasonName,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(seasonName))
        {
            return Result.Failure<IReadOnlyList<ExternalProviderFixtureDto>>(Errors.ExternalProvider.MissingSeasonId);
        }

        logger.LogInformation("Running long term sync (season {SeasonId}) for league {LeagueId}.", seasonName, providerLeagueId);
        return await FetchAndMapFixturesAsync("eventsseason.php", providerLeagueId, seasonName, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<ExternalProviderSportDto>>> FetchSportsAsync(CancellationToken cancellationToken = default)
    {
        var apiResult = await api.FetchAsync<TheSportsDbSportsResponse>("all_sports.php", cancellationToken);

        if (apiResult.IsFailure)
            return Result.Failure<IReadOnlyList<ExternalProviderSportDto>>(apiResult.Error);

        if (apiResult.Value.Sports is null || apiResult.Value.Sports.Length == 0)
            return Result.Success<IReadOnlyList<ExternalProviderSportDto>>([]);

        var mapped = apiResult.Value.Sports
            .Where(s => !string.IsNullOrWhiteSpace(s.IdSport) && !string.IsNullOrWhiteSpace(s.StrSport))
            .Select(s => new ExternalProviderSportDto(
                ProviderId: s.IdSport!,
                ProviderKey: ProviderKey,
                Name: s.StrSport!))
            .ToList();

        return Result.Success<IReadOnlyList<ExternalProviderSportDto>>(mapped);
    }

    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<ExternalProviderLeagueDto>>> FetchLeaguesAsync(CancellationToken cancellationToken = default)
    {
        var apiResult = await api.FetchAsync<TheSportsDbLeaguesResponse>("all_leagues.php", cancellationToken);

        if (apiResult.IsFailure)
            return Result.Failure<IReadOnlyList<ExternalProviderLeagueDto>>(apiResult.Error);

        if (apiResult.Value.Leagues is null || apiResult.Value.Leagues.Length == 0)
            return Result.Success<IReadOnlyList<ExternalProviderLeagueDto>>([]);

        var mapped = apiResult.Value.Leagues
            .Where(l => !string.IsNullOrWhiteSpace(l.IdLeague)
                && !string.IsNullOrWhiteSpace(l.StrSport)
                && !string.IsNullOrWhiteSpace(l.StrLeague))
            .Select(l => new ExternalProviderLeagueDto(
                ProviderId: l.IdLeague!,
                ProviderKey: ProviderKey,
                ProviderSportName: l.StrSport!,
                Name: l.StrLeague!,
                Country: string.Empty))
            .ToList();

        return Result.Success<IReadOnlyList<ExternalProviderLeagueDto>>(mapped);
    }

    private async Task<Result<IReadOnlyList<ExternalProviderFixtureDto>>> FetchAndMapFixturesAsync(
        string relativePath,
        string leagueId,
        string? seasonId,
        CancellationToken cancellationToken)
    {
        var query = new Dictionary<string, string?>
        {
            ["id"] = leagueId
        };

        if (!string.IsNullOrWhiteSpace(seasonId))
            query["s"] = seasonId;

        var requestUri = QueryHelpers.AddQueryString(relativePath, query);

        var apiResult = await api.FetchAsync<TheSportsDbEventsResponse>(requestUri, cancellationToken);
        if (apiResult.IsFailure)
            return Result.Failure<IReadOnlyList<ExternalProviderFixtureDto>>(apiResult.Error);

        var data = apiResult.Value;

        if (data?.Events is null || data.Events.Length == 0)
            return Result.Success<IReadOnlyList<ExternalProviderFixtureDto>>([]);

        var mapped = new List<ExternalProviderFixtureDto>(data.Events.Length);
        var dropped = 0;

        foreach (var apiEvent in data.Events)
        {
            var mapResult = fixtureMapper.MapToDto(apiEvent, relativePath);
            if (mapResult.Dto is null)
            {
                dropped++;
                FixturesIntegrationMetrics.EventsDropped.Add(
                    1,
                    new KeyValuePair<string, object?>("provider", ProviderKey.Value),
                    new KeyValuePair<string, object?>("reason", mapResult.DropReason ?? "unknown"));

                logger.LogWarning(
                    "Dropped TheSportsDb event {EventId} for {Path}: {DropReason}",
                    apiEvent.IdEvent ?? "(null)",
                    relativePath,
                    mapResult.DropReason);
                continue;
            }

            mapped.Add(mapResult.Dto);
        }

        if (dropped > 0)
        {
            logger.LogWarning(
                "Dropped {DroppedCount} of {TotalCount} TheSportsDb events for {Path} due to invalid mapping.",
                dropped,
                data.Events.Length,
                relativePath);
        }

        if (mapped.Count == 0)
            return Result.Failure<IReadOnlyList<ExternalProviderFixtureDto>>(Errors.ExternalProvider.InvalidPayload);

        return Result.Success<IReadOnlyList<ExternalProviderFixtureDto>>(mapped);
    }
}

/// <summary>
/// Minimal query-string helper to avoid an ASP.NET Core dependency in Integration.
/// </summary>
file static class QueryHelpers
{
    public static string AddQueryString(string path, IDictionary<string, string?> values)
    {
        var query = string.Join(
            "&",
            values
                .Where(pair => !string.IsNullOrWhiteSpace(pair.Value))
                .Select(pair => $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value!)}"));

        return string.IsNullOrEmpty(query) ? path : $"{path}?{query}";
    }
}
