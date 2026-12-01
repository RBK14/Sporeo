// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.EntityFrameworkCore;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using Sporeo.Fixtures.Application.Sports.Data;
using Sporeo.Fixtures.Domain.Sports;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.QueryFilters;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing.Repositories;

internal sealed class SportRepository(FixturesDbContext dbContext) : ISportRepository
{
    public Task<Sport?> GetByIdAsync(SportId id, CancellationToken cancellationToken = default) =>
        dbContext.Sports.SingleOrDefaultAsync(sport => sport.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Sport>> GetByExternalProviderIdsAsync(
        ExternalProviderKey providerKey,
        IEnumerable<string> providerIds,
        CancellationToken cancellationToken = default)
    {
        var ids = providerIds as IList<string> ?? providerIds.ToList();
        if (ids.Count == 0)
            return [];

        return await dbContext.Sports
            .Where(sport => sport.ExternalProviderKey == providerKey
                && sport.ExternalProviderId != null
                && ids.Contains(sport.ExternalProviderId))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Sport>> GetByIdsAsync(
        IEnumerable<SportId> ids,
        CancellationToken cancellationToken = default)
    {
        var idList = ids as IList<SportId> ?? ids.ToList();
        if (idList.Count == 0)
            return [];

        return await dbContext.Sports
            .Where(sport => idList.Contains(sport.Id))
            .ToListAsync(cancellationToken);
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

        return await dbContext.Sports
            .IncludeSoftDeleted()
            .AsNoTracking()
            .Where(sport => sport.IsDeleted && idList.Contains(sport.Id))
            .Select(sport => sport.Id)
            .ToListAsync(cancellationToken);
    }

    public void Add(Sport sport) => dbContext.Sports.Add(sport);
}
