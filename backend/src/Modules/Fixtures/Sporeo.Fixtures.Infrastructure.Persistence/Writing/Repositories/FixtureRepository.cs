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
    private const int IdChunkSize = 500;

    public Task<Fixture?> GetByIdAsync(FixtureId id, CancellationToken cancellationToken = default) =>
        dbContext.Fixtures.SingleOrDefaultAsync(fixture => fixture.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Fixture>> GetByIdsAsync(
        IEnumerable<FixtureId> ids,
        CancellationToken cancellationToken = default)
    {
        var fixtureIds = ids.Distinct().ToArray();
        if (fixtureIds.Length == 0)
            return [];

        var results = new List<Fixture>(fixtureIds.Length);
        foreach (var chunk in fixtureIds.Chunk(IdChunkSize))
        {
            var fixtures = await dbContext.Fixtures
                .Where(fixture => chunk.Contains(fixture.Id))
                .ToListAsync(cancellationToken);

            results.AddRange(fixtures);
        }

        return results;
    }

    public Task<Fixture?> GetByIdIncludingDeletedAsync(FixtureId id, CancellationToken cancellationToken = default) =>
        dbContext.Fixtures
            .IncludeSoftDeleted()
            .SingleOrDefaultAsync(fixture => fixture.Id == id, cancellationToken);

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
                && (((fixture.Status == FixtureStatus.Scheduled || fixture.Status == FixtureStatus.Unknown)
                        && fixture.StartDate > now)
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
