using Microsoft.EntityFrameworkCore;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using Sporeo.Fixtures.Application.Fixtures.Data;
using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.QueryFilters;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing.Repositories;

internal sealed class FixtureRepository(FixturesDbContext dbContext) : IFixtureRepository
{
    private const int ProviderIdChunkSize = 500;
    private const int IdChunkSize = 500;

    public Task<Fixture?> GetByIdAsync(FixtureId id, CancellationToken cancellationToken = default) =>
        dbContext.Fixtures.SingleOrDefaultAsync(fixture => fixture.Id == id, cancellationToken);

    public Task<Fixture?> GetByExternalProviderAsync(
        string providerName,
        string providerId,
        CancellationToken cancellationToken = default) =>
        dbContext.Fixtures.SingleOrDefaultAsync(
            fixture => fixture.ExternalProviderName == providerName
                && fixture.ExternalProviderId == providerId,
            cancellationToken);

    public async Task<IReadOnlyList<Fixture>> GetByExternalProviderIdsAsync(
        string providerName,
        IEnumerable<string> providerIds,
        CancellationToken cancellationToken = default)
    {
        var ids = providerIds as IList<string> ?? providerIds.ToList();
        if (ids.Count == 0)
            return [];

        var results = new List<Fixture>();
        foreach (var chunk in ids.Chunk(ProviderIdChunkSize))
        {
            var chunkIds = chunk.ToArray();
            var fixtures = await dbContext.Fixtures
                .Where(fixture => fixture.ExternalProviderName == providerName
                    && fixture.ExternalProviderId != null
                    && chunkIds.Contains(fixture.ExternalProviderId))
                .ToListAsync(cancellationToken);

            results.AddRange(fixtures);
        }

        return results;
    }

    public Task<Fixture?> GetByIdIncludingDeletedAsync(FixtureId id, CancellationToken cancellationToken = default) =>
        dbContext.Fixtures
            .IncludeSoftDeleted()
            .SingleOrDefaultAsync(fixture => fixture.Id == id, cancellationToken);

    public async Task<IReadOnlySet<string>> GetDeletedExternalProviderIdsAsync(
        string providerName,
        IEnumerable<string> providerIds,
        CancellationToken cancellationToken = default)
    {
        var ids = providerIds as IList<string> ?? providerIds.ToList();
        var results = new HashSet<string>(StringComparer.Ordinal);
        if (ids.Count == 0)
            return results;

        foreach (var chunk in ids.Chunk(ProviderIdChunkSize))
        {
            var chunkIds = chunk.ToArray();
            var deletedIds = await dbContext.Fixtures
                .IncludeSoftDeleted()
                .Where(fixture => fixture.IsDeleted
                    && fixture.ExternalProviderName == providerName
                    && fixture.ExternalProviderId != null
                    && chunkIds.Contains(fixture.ExternalProviderId))
                .Select(fixture => fixture.ExternalProviderId!)
                .ToListAsync(cancellationToken);

            results.UnionWith(deletedIds);
        }

        return results;
    }

    public async Task<IReadOnlyList<Fixture>> GetBySportIdAsync(
        SportId sportId,
        CancellationToken cancellationToken = default) =>
        await dbContext.Fixtures
            .Where(fixture => fixture.SportId == sportId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Fixture>> GetByLeagueIdsAsync(
        IReadOnlyCollection<LeagueId> leagueIds,
        SportId? excludingSportId = null,
        CancellationToken cancellationToken = default)
    {
        if (leagueIds.Count == 0)
            return [];

        var results = new List<Fixture>();
        foreach (var chunk in leagueIds.Chunk(IdChunkSize))
        {
            var chunkIds = chunk.Cast<LeagueId?>().ToArray();
            var fixtures = await ExcludingSport(
                    dbContext.Fixtures.Where(fixture => chunkIds.Contains(fixture.LeagueId)),
                    excludingSportId)
                .ToListAsync(cancellationToken);

            results.AddRange(fixtures);
        }

        return results;
    }

    public async Task<IReadOnlyList<Fixture>> GetBySeasonIdsAsync(
        IReadOnlyCollection<SeasonId> seasonIds,
        SportId? excludingSportId = null,
        CancellationToken cancellationToken = default)
    {
        if (seasonIds.Count == 0)
            return [];

        var results = new List<Fixture>();
        foreach (var chunk in seasonIds.Chunk(IdChunkSize))
        {
            var chunkIds = chunk.Cast<SeasonId?>().ToArray();
            var fixtures = await ExcludingSport(
                    dbContext.Fixtures.Where(fixture => chunkIds.Contains(fixture.SeasonId)),
                    excludingSportId)
                .ToListAsync(cancellationToken);

            results.AddRange(fixtures);
        }

        return results;
    }

    public async Task<IReadOnlyList<Fixture>> GetUpcomingByVenueIdAsync(
        VenueId venueId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default) =>
        await dbContext.Fixtures
            .Where(fixture => fixture.VenueId == venueId
                && ((fixture.Status == FixtureStatus.Scheduled && fixture.StartDate > now)
                    // A postponed fixture has not been played yet, even when its original date has passed.
                    || fixture.Status == FixtureStatus.Postponed))
            .ToListAsync(cancellationToken);

    public Task<FixtureLockTargets?> GetLockTargetsAsync(FixtureId id, CancellationToken cancellationToken = default) =>
        dbContext.Fixtures
            .AsNoTracking()
            .IncludeSoftDeleted()
            .Where(fixture => fixture.Id == id)
            .Select(fixture => new FixtureLockTargets(fixture.LeagueId, fixture.VenueId))
            .SingleOrDefaultAsync(cancellationToken);

    public void Add(Fixture fixture) => dbContext.Fixtures.Add(fixture);

    private static IQueryable<Fixture> ExcludingSport(IQueryable<Fixture> query, SportId? excludingSportId) =>
        excludingSportId is null
            ? query
            : query.Where(fixture => fixture.SportId != excludingSportId);
}
