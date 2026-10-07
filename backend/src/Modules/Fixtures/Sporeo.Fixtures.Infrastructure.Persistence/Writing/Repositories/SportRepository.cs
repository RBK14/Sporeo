using Microsoft.EntityFrameworkCore;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.QueryFilters;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing.Repositories;

internal sealed class SportRepository(FixturesDbContext dbContext) : ISportRepository
{
    private const int ProviderIdChunkSize = 500;

    public Task<Sport?> GetByIdAsync(SportId id, CancellationToken cancellationToken = default) =>
        dbContext.Sports.SingleOrDefaultAsync(sport => sport.Id == id, cancellationToken);

    public Task<Sport?> GetByExternalProviderAsync(
        string providerName,
        string providerId,
        CancellationToken cancellationToken = default) =>
        dbContext.Sports.SingleOrDefaultAsync(
            sport => sport.ExternalProviderName == providerName
                && sport.ExternalProviderId == providerId,
            cancellationToken);

    public async Task<IReadOnlyList<Sport>> GetByExternalProviderIdsAsync(
        string providerName,
        IEnumerable<string> providerIds,
        CancellationToken cancellationToken = default)
    {
        var ids = providerIds as IList<string> ?? providerIds.ToList();
        if (ids.Count == 0)
            return [];

        var results = new List<Sport>();
        foreach (var chunk in ids.Chunk(ProviderIdChunkSize))
        {
            var chunkIds = chunk.ToArray();
            var sports = await dbContext.Sports
                .Where(sport => sport.ExternalProviderName == providerName
                    && sport.ExternalProviderId != null
                    && chunkIds.Contains(sport.ExternalProviderId))
                .ToListAsync(cancellationToken);

            results.AddRange(sports);
        }

        return results;
    }

    public async Task<IReadOnlyList<Sport>> GetByIdsAsync(
        IEnumerable<SportId> ids,
        CancellationToken cancellationToken = default)
    {
        var idList = ids as IList<SportId> ?? ids.ToList();
        if (idList.Count == 0)
            return [];

        var results = new List<Sport>();
        foreach (var chunk in idList.Chunk(ProviderIdChunkSize))
        {
            var chunkIds = chunk.ToArray();
            var sports = await dbContext.Sports
                .Where(sport => chunkIds.Contains(sport.Id))
                .ToListAsync(cancellationToken);

            results.AddRange(sports);
        }

        return results;
    }

    public Task<Sport?> GetByIdIncludingDeletedAsync(SportId id, CancellationToken cancellationToken = default) =>
        dbContext.Sports
            .IncludeSoftDeleted()
            .SingleOrDefaultAsync(sport => sport.Id == id, cancellationToken);

    public async Task<IReadOnlyList<SportId>> GetDeletedIdsAsync(
        IEnumerable<SportId> ids,
        CancellationToken cancellationToken = default)
    {
        var idList = ids as IList<SportId> ?? ids.ToList();
        if (idList.Count == 0)
            return [];

        var results = new List<SportId>();
        foreach (var chunk in idList.Chunk(ProviderIdChunkSize))
        {
            var chunkIds = chunk.ToArray();
            var deletedIds = await dbContext.Sports
                .IncludeSoftDeleted()
                .AsNoTracking()
                .Where(sport => sport.IsDeleted && chunkIds.Contains(sport.Id))
                .Select(sport => sport.Id)
                .ToListAsync(cancellationToken);

            results.AddRange(deletedIds);
        }

        return results;
    }

    public void Add(Sport sport) => dbContext.Sports.Add(sport);
}
