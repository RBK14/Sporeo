// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.EntityFrameworkCore;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using Sporeo.Fixtures.Application.Leagues.Data;
using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.QueryFilters;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing.Repositories;

internal sealed class LeagueRepository(FixturesDbContext dbContext) : ILeagueRepository
{
    public Task<League?> GetByIdAsync(LeagueId id, CancellationToken cancellationToken = default) =>
        dbContext.Leagues.SingleOrDefaultAsync(league => league.Id == id, cancellationToken);

    public async Task<IReadOnlyList<League>> GetByExternalProviderIdsAsync(
        ExternalProviderKey providerKey,
        IEnumerable<string> providerIds,
        CancellationToken cancellationToken = default)
    {
        var ids = providerIds as IList<string> ?? providerIds.ToList();
        if (ids.Count == 0)
            return [];

        return await dbContext.Leagues
            .Where(league => league.ExternalProviderKey == providerKey
                && league.ExternalProviderId != null
                && ids.Contains(league.ExternalProviderId))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<League>> GetByIdsAsync(
        IEnumerable<LeagueId> ids,
        CancellationToken cancellationToken = default)
    {
        var idList = ids as IList<LeagueId> ?? ids.ToList();
        if (idList.Count == 0)
            return [];

        return await dbContext.Leagues
            .Where(league => idList.Contains(league.Id))
            .ToListAsync(cancellationToken);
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

        return await dbContext.Leagues
            .IncludeSoftDeleted()
            .AsNoTracking()
            .Where(league => league.IsDeleted && idList.Contains(league.Id))
            .Select(league => league.Id)
            .ToListAsync(cancellationToken);
    }

    public void Add(League league) => dbContext.Leagues.Add(league);
}
