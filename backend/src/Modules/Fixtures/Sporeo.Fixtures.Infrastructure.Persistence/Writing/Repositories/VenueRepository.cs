// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.EntityFrameworkCore;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.QueryFilters;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing.Repositories;

internal sealed class VenueRepository(FixturesDbContext dbContext) : IVenueRepository
{
    public Task<Venue?> GetByIdAsync(VenueId id, CancellationToken cancellationToken = default) =>
        dbContext.Venues.SingleOrDefaultAsync(venue => venue.Id == id, cancellationToken);

    public Task<Venue?> GetByIdIncludingDeletedAsync(VenueId id, CancellationToken cancellationToken = default) =>
        dbContext.Venues
            .IncludeSoftDeleted()
            .SingleOrDefaultAsync(venue => venue.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Venue>> GetByIdsAsync(
        IEnumerable<VenueId> ids,
        CancellationToken cancellationToken = default)
    {
        var venueIds = ids.Distinct().ToArray();
        if (venueIds.Length == 0)
            return [];

        return await dbContext.Venues
            .Where(venue => venueIds.Contains(venue.Id))
            .ToListAsync(cancellationToken);
    }

    public Task<VenueGeocodingInput?> GetGeocodingInputAsync(VenueId id, CancellationToken cancellationToken = default) =>
        dbContext.Venues
            .AsNoTracking()
            .Where(venue => venue.Id == id)
            .Select(venue => new VenueGeocodingInput(
                venue.Name,
                venue.Address == null ? null : venue.Address.Street,
                venue.Address == null ? null : venue.Address.City,
                venue.Address == null ? null : venue.Address.Country,
                venue.Coordinates != null))
            .SingleOrDefaultAsync(cancellationToken);

    public void Add(Venue venue) => dbContext.Venues.Add(venue);
}
