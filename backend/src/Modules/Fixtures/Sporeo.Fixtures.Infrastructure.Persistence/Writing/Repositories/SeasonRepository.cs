using Microsoft.EntityFrameworkCore;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using Sporeo.Fixtures.Application.Seasons.Data;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.QueryFilters;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing.Repositories;

internal sealed class SeasonRepository(FixturesDbContext dbContext) : ISeasonRepository
{
    private const int IdChunkSize = 500;

    public Task<Season?> GetByIdAsync(SeasonId id, CancellationToken cancellationToken = default) =>
        dbContext.Seasons.SingleOrDefaultAsync(season => season.Id == id, cancellationToken);

    public Task<Season?> GetByExternalProviderAsync(
        string providerName,
        string providerId,
        CancellationToken cancellationToken = default) =>
        dbContext.Seasons.SingleOrDefaultAsync(
            season => season.ExternalProviderName == providerName
                && season.ExternalProviderId == providerId,
            cancellationToken);

    public Task<List<Season>> GetByLeagueIdAsync(
        LeagueId leagueId,
        CancellationToken cancellationToken = default) =>
        dbContext.Seasons.Where(season => season.LeagueId == leagueId).ToListAsync(cancellationToken);

    public Task<Season?> GetByIdIncludingDeletedAsync(SeasonId id, CancellationToken cancellationToken = default) =>
        dbContext.Seasons
            .IncludeSoftDeleted()
            .SingleOrDefaultAsync(season => season.Id == id, cancellationToken);

    public Task<LeagueId?> GetLeagueIdIncludingDeletedAsync(SeasonId id, CancellationToken cancellationToken = default) =>
        dbContext.Seasons
            .IncludeSoftDeleted()
            .AsNoTracking()
            .Where(season => season.Id == id)
            .Select(season => (LeagueId?)season.LeagueId)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<Season>> GetByLeagueIdsAsync(
        IReadOnlyCollection<LeagueId> leagueIds,
        CancellationToken cancellationToken = default)
    {
        if (leagueIds.Count == 0)
            return [];

        var results = new List<Season>();
        foreach (var chunk in leagueIds.Chunk(IdChunkSize))
        {
            var seasons = await dbContext.Seasons
                .Where(season => chunk.Contains(season.LeagueId))
                .ToListAsync(cancellationToken);

            results.AddRange(seasons);
        }

        return results;
    }

    public async Task<IReadOnlySet<string>> GetDeletedNamesByLeagueIdAsync(
        LeagueId leagueId,
        CancellationToken cancellationToken = default)
    {
        var names = await dbContext.Seasons
            .IncludeSoftDeleted()
            .Where(season => season.IsDeleted && season.LeagueId == leagueId)
            .Select(season => season.Name)
            .Distinct()
            .ToListAsync(cancellationToken);

        return names.ToHashSet(StringComparer.Ordinal);
    }

    public void Add(Season season) => dbContext.Seasons.Add(season);
}
