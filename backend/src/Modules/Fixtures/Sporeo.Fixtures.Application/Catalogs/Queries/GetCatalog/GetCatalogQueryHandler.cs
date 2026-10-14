using Sporeo.BuildingBlocks.Application.Abstractions.Caching;
using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.BuildingBlocks.Application.Pagination;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Fixtures.Application.Catalogs.Abstractions;
using Sporeo.Fixtures.Application.Catalogs.Common;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Application.Catalogs.Queries.GetCatalog;

/// <summary>
/// Loads a paged sports catalog from cache (or the external provider), enriched with local monitoring status.
/// </summary>
internal sealed class GetCatalogQueryHandler(
    ILeagueReadStore leagueReadStore,
    ISportReadStore sportReadStore,
    ICacheService cacheService,
    IExternalProviderCatalogClient externalClient) : IQueryHandler<GetCatalogQuery, PagedResult<CatalogSportReadModel>>
{
    /// <inheritdoc />
    public async Task<Result<PagedResult<CatalogSportReadModel>>> Handle(GetCatalogQuery request, CancellationToken cancellationToken)
    {
        var providerKey = externalClient.ProviderKey;
        var sportsCacheKey = CatalogCacheKeys.SportsKey(providerKey);
        var leaguesCacheKey = CatalogCacheKeys.LeaguesKey(providerKey);

        var cachedSports = await cacheService.GetAsync<List<ExternalProviderSportDto>>(sportsCacheKey, cancellationToken) ?? [];
        var cachedLeagues = await cacheService.GetAsync<List<ExternalProviderLeagueDto>>(leaguesCacheKey, cancellationToken) ?? [];

        if (cachedSports.Count == 0 || cachedLeagues.Count == 0)
        {
            var externalSports = await externalClient.FetchSportsAsync(cancellationToken);
            var externalLeagues = await externalClient.FetchLeaguesAsync(cancellationToken);

            if (externalSports.IsFailure)
                return Result.Failure<PagedResult<CatalogSportReadModel>>(externalSports.Error);

            if (externalLeagues.IsFailure)
                return Result.Failure<PagedResult<CatalogSportReadModel>>(externalLeagues.Error);

            cachedSports = externalSports.Value.ToList();
            cachedLeagues = externalLeagues.Value.ToList();

            await cacheService.SetAsync(sportsCacheKey, externalSports.Value, TimeSpan.FromHours(12), cancellationToken);
            await cacheService.SetAsync(leaguesCacheKey, externalLeagues.Value, TimeSpan.FromHours(12), cancellationToken);
        }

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
