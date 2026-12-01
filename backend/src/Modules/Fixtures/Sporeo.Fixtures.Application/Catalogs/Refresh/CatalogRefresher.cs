// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Caching;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Catalogs.Abstractions;
using Sporeo.Fixtures.Application.Catalogs.Common;
using Errors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Application.Catalogs.Refresh;

/// <summary>
/// Fetches the sports and leagues of the external provider and caches them for the admin catalog.
/// </summary>
/// <remarks>
/// The entries never expire: the next refresh overwrites them, so the catalog never disappears between refreshes,
/// and a failed refresh keeps the last good catalog. Nothing is written unless both lists were fetched and are not
/// empty, since the readers treat an empty list as a missing catalog.
/// <para>
/// Every call to the provider records its time first, whatever its outcome, and a manual request within the cooldown
/// after that time is skipped. A failed attempt therefore holds back the requests of an administrator too: while the
/// provider rate limits or is down, repeated requests would only spend the request budget the fixture sync shares.
/// </para>
/// </remarks>
internal sealed class CatalogRefresher(
    IExternalProviderCatalogClient catalogClient,
    ICacheService cacheService,
    TimeProvider? timeProvider = null) : ICatalogRefresher
{
    /// <summary>
    /// The minimum time between two calls to the provider before a manual request is served again.
    /// </summary>
    internal static readonly TimeSpan ManualCooldown = TimeSpan.FromMinutes(5);

    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    /// <inheritdoc />
    public async Task<Result<CatalogRefreshOutcome>> RefreshAsync(
        CatalogRefreshMode mode,
        CancellationToken cancellationToken)
    {
        var providerKey = catalogClient.ProviderKey;
        var sportsKey = CatalogCacheKeys.SportsKey(providerKey);
        var leaguesKey = CatalogCacheKeys.LeaguesKey(providerKey);
        var attemptedAtKey = CatalogCacheKeys.AttemptedAtKey(providerKey);

        if (mode == CatalogRefreshMode.IfEmpty && await IsCachedAsync(sportsKey, leaguesKey, cancellationToken))
            return Result.Success(CatalogRefreshOutcome.Skipped);

        if (mode == CatalogRefreshMode.Manual)
        {
            var attemptedAt = await cacheService.GetAsync<DateTimeOffset?>(attemptedAtKey, cancellationToken);
            if (attemptedAt is { } last && _timeProvider.GetUtcNow() - last < ManualCooldown)
                return Result.Success(CatalogRefreshOutcome.Skipped);
        }

        await cacheService.SetAsync(attemptedAtKey, _timeProvider.GetUtcNow(), cancellationToken: cancellationToken);

        var sports = await catalogClient.FetchSportsAsync(cancellationToken);
        if (sports.IsFailure)
            return Result.Failure<CatalogRefreshOutcome>(sports.Error);

        var leagues = await catalogClient.FetchLeaguesAsync(cancellationToken);
        if (leagues.IsFailure)
            return Result.Failure<CatalogRefreshOutcome>(leagues.Error);

        if (sports.Value.Count == 0 || leagues.Value.Count == 0)
            return Result.Failure<CatalogRefreshOutcome>(Errors.ExternalProvider.InvalidPayload);

        await cacheService.SetAsync(sportsKey, sports.Value, cancellationToken: cancellationToken);
        await cacheService.SetAsync(leaguesKey, leagues.Value, cancellationToken: cancellationToken);

        return Result.Success(CatalogRefreshOutcome.Refreshed);
    }

    private async Task<bool> IsCachedAsync(string sportsKey, string leaguesKey, CancellationToken cancellationToken)
    {
        var sports = await cacheService.GetAsync<List<ExternalProviderSportDto>>(sportsKey, cancellationToken);
        var leagues = await cacheService.GetAsync<List<ExternalProviderLeagueDto>>(leaguesKey, cancellationToken);

        return sports is { Count: > 0 } && leagues is { Count: > 0 };
    }
}
