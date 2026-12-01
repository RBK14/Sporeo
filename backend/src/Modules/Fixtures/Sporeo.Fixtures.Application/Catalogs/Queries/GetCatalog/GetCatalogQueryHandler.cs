// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Caching;
using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Catalogs.Abstractions;
using Sporeo.Fixtures.Application.Catalogs.Common;
using Sporeo.Fixtures.Application.Common.ExternalProviders;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;
using Errors = Sporeo.Fixtures.Application.Common.Errors;

namespace Sporeo.Fixtures.Application.Catalogs.Queries.GetCatalog;

/// <summary>
/// Loads a paged sports catalog from the cache, enriched with local monitoring status.
/// </summary>
/// <remarks>
/// Only the worker calls the external provider: it loads the catalog into the cache on start and refreshes it
/// periodically. An empty cache is reported as <see cref="Errors.Catalog.Unavailable"/> instead of being filled here.
/// </remarks>
internal sealed class GetCatalogQueryHandler(
    ILeagueReadStore leagueReadStore,
    ISportReadStore sportReadStore,
    ICacheService cacheService) : IQueryHandler<GetCatalogQuery, PagedResult<CatalogSportReadModel>>
{
    /// <inheritdoc />
    public async Task<Result<PagedResult<CatalogSportReadModel>>> Handle(GetCatalogQuery request, CancellationToken cancellationToken)
    {
        var providerKey = KnownExternalProviders.TheSportsDb.Key;

        var cachedSports = await cacheService.GetAsync<List<ExternalProviderSportDto>>(
            CatalogCacheKeys.SportsKey(providerKey),
            cancellationToken) ?? [];
        var cachedLeagues = await cacheService.GetAsync<List<ExternalProviderLeagueDto>>(
            CatalogCacheKeys.LeaguesKey(providerKey),
            cancellationToken) ?? [];

        if (cachedSports.Count == 0 || cachedLeagues.Count == 0)
            return Result.Failure<PagedResult<CatalogSportReadModel>>(Errors.Catalog.Unavailable);

        // A page beyond the end is empty. Checked on the long offset, so a huge PageNumber cannot overflow the int cast below.
        if (request.Pagination.Offset >= cachedSports.Count)
        {
            return Result.Success(new PagedResult<CatalogSportReadModel>(
                [],
                cachedSports.Count,
                request.Pagination));
        }

        // Catalog size is small (dozens of sports); page in memory after cache load.
        var pagedSportDtos = cachedSports
            .Skip((int)request.Pagination.Offset)
            .Take(request.Pagination.PageSize)
            .ToList();

        var sportKeys = pagedSportDtos
            .Select(s => (s.ProviderKey, s.Name))
            .ToHashSet();

        var pagedLeaguesDto = cachedLeagues
            .Where(l => sportKeys.Contains((l.ProviderKey, l.ProviderSportName)))
            .ToList();

        var sportStatusesByProvider = new Dictionary<(ExternalProviderKey ProviderKey, string ProviderId), SportId>();
        foreach (var group in pagedSportDtos.GroupBy(s => s.ProviderKey))
        {
            var statuses = await sportReadStore.GetSportStatusesAsync(
                group.Key,
                group.Select(s => s.ProviderId),
                cancellationToken);

            foreach (var (providerId, sportId) in statuses)
                sportStatusesByProvider[(group.Key, providerId)] = sportId;
        }

        var leagueStatusesByProvider = new Dictionary<(ExternalProviderKey ProviderKey, string ProviderId), (LeagueId Id, bool IsMonitored)>();
        foreach (var group in pagedLeaguesDto.GroupBy(l => l.ProviderKey))
        {
            var statuses = await leagueReadStore.GetLeagueStatusesAsync(
                group.Key,
                group.Select(l => l.ProviderId),
                cancellationToken);

            foreach (var (providerId, status) in statuses)
                leagueStatusesByProvider[(group.Key, providerId)] = status;
        }

        var pagedSports = pagedSportDtos
            .Select(sport =>
            {
                SportId? localSportId = sportStatusesByProvider.TryGetValue(
                    (sport.ProviderKey, sport.ProviderId),
                    out var sportId)
                    ? sportId
                    : null;

                return new CatalogSportReadModel(
                    localSportId,
                    sport.ProviderId,
                    sport.ProviderKey.Value,
                    sport.Name,
                    pagedLeaguesDto
                        .Where(league =>
                            league.ProviderKey == sport.ProviderKey
                            && league.ProviderSportName == sport.Name)
                        .Select(league =>
                        {
                            var existsInDb = leagueStatusesByProvider.TryGetValue(
                                (league.ProviderKey, league.ProviderId),
                                out var dbStatus);

                            return new CatalogLeagueReadModel(
                                existsInDb ? dbStatus.Id : null,
                                league.ProviderId,
                                league.ProviderKey.Value,
                                league.Name,
                                existsInDb && dbStatus.IsMonitored);
                        })
                        .ToList());
            })
            .ToList();

        return Result.Success(new PagedResult<CatalogSportReadModel>(
            pagedSports,
            cachedSports.Count,
            request.Pagination));
    }
}
