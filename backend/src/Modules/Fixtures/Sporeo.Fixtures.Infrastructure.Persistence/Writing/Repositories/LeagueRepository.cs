using Microsoft.EntityFrameworkCore;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.QueryFilters;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing.Repositories;

internal sealed class LeagueRepository(FixturesDbContext dbContext) : ILeagueRepository
{
    private const int ProviderIdChunkSize = 500;

    public Task<League?> GetByIdAsync(LeagueId id, CancellationToken cancellationToken = default) =>
        dbContext.Leagues.SingleOrDefaultAsync(league => league.Id == id, cancellationToken);

    public Task<League?> GetByExternalProviderAsync(
        string providerName,
        string providerId,
        CancellationToken cancellationToken = default) =>
        dbContext.Leagues.SingleOrDefaultAsync(
            league => league.ExternalProviderName == providerName
                && league.ExternalProviderId == providerId,
            cancellationToken);

    public async Task<IReadOnlyList<League>> GetByExternalProviderIdsAsync(
        string providerName,
        IEnumerable<string> providerIds,
        CancellationToken cancellationToken = default)
    {
        var ids = providerIds as IList<string> ?? providerIds.ToList();
        if (ids.Count == 0)
            return [];

        var results = new List<League>();
        foreach (var chunk in ids.Chunk(ProviderIdChunkSize))
        {
            var chunkIds = chunk.ToArray();
            var leagues = await dbContext.Leagues
                .Where(league => league.ExternalProviderName == providerName
                    && league.ExternalProviderId != null
                    && chunkIds.Contains(league.ExternalProviderId))
                .ToListAsync(cancellationToken);

            results.AddRange(leagues);
        }

        return results;
    }

    public async Task<IReadOnlyList<League>> GetByIdsAsync(
        IEnumerable<LeagueId> ids,
        CancellationToken cancellationToken = default)
    {
        var idList = ids as IList<LeagueId> ?? ids.ToList();
        if (idList.Count == 0)
            return [];

        var results = new List<League>();
        foreach (var chunk in idList.Chunk(ProviderIdChunkSize))
        {
            var chunkIds = chunk.ToArray();
            var leagues = await dbContext.Leagues
                .Where(league => chunkIds.Contains(league.Id))
                .ToListAsync(cancellationToken);

            results.AddRange(leagues);
        }

        return results;
    }

    public Task<League?> GetByIdIncludingDeletedAsync(LeagueId id, CancellationToken cancellationToken = default) =>
        dbContext.Leagues
            .IncludeSoftDeleted()
            .SingleOrDefaultAsync(league => league.Id == id, cancellationToken);

    public async Task<IReadOnlyList<League>> GetBySportIdAsync(
        SportId sportId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Leagues
            .Where(league => league.SportId == sportId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LeagueId>> GetDeletedIdsAsync(
        IEnumerable<LeagueId> ids,
        CancellationToken cancellationToken = default)
    {
        var idList = ids as IList<LeagueId> ?? ids.ToList();
        if (idList.Count == 0)
            return [];

        var results = new List<LeagueId>();
        foreach (var chunk in idList.Chunk(ProviderIdChunkSize))
        {
            var chunkIds = chunk.ToArray();
            var deletedIds = await dbContext.Leagues
                .IncludeSoftDeleted()
                .AsNoTracking()
                .Where(league => league.IsDeleted && chunkIds.Contains(league.Id))
                .Select(league => league.Id)
                .ToListAsync(cancellationToken);

            results.AddRange(deletedIds);
        }

        return results;
    }

    public void Add(League league) => dbContext.Leagues.Add(league);
}
