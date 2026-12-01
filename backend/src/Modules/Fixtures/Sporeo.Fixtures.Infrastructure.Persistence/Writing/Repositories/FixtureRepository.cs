// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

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
    public Task<Fixture?> GetByIdAsync(FixtureId id, CancellationToken cancellationToken = default) =>
        dbContext.Fixtures.SingleOrDefaultAsync(fixture => fixture.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Fixture>> GetByIdsAsync(
        IEnumerable<FixtureId> ids,
        CancellationToken cancellationToken = default)
    {
        var fixtureIds = ids.Distinct().ToArray();
        if (fixtureIds.Length == 0)
            return [];

        return await dbContext.Fixtures
            .Where(fixture => fixtureIds.Contains(fixture.Id))
            .ToListAsync(cancellationToken);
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

        var ids = leagueIds.Cast<LeagueId?>().ToArray();
        return await ExcludingSport(
                dbContext.Fixtures.Where(fixture => ids.Contains(fixture.LeagueId)),
                excludingSportId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Fixture>> GetBySeasonIdsAsync(
        IReadOnlyCollection<SeasonId> seasonIds,
        SportId? excludingSportId = null,
        CancellationToken cancellationToken = default)
    {
        if (seasonIds.Count == 0)
            return [];

        var ids = seasonIds.Cast<SeasonId?>().ToArray();
        return await ExcludingSport(
                dbContext.Fixtures.Where(fixture => ids.Contains(fixture.SeasonId)),
                excludingSportId)
            .ToListAsync(cancellationToken);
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
