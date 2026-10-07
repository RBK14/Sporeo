using Microsoft.EntityFrameworkCore;
using Sporeo.Fixtures.Infrastructure.Persistence.Writing;
using Sporeo.Fixtures.Application.Venues.Data;
using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.QueryFilters;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing.Repositories;

internal sealed class VenueRepository(FixturesDbContext dbContext) : IVenueRepository
{
    private const int ProviderIdChunkSize = 500;

    public Task<Venue?> GetByIdAsync(VenueId id, CancellationToken cancellationToken = default) =>
        dbContext.Venues.SingleOrDefaultAsync(venue => venue.Id == id, cancellationToken);

    public Task<Venue?> GetByExternalProviderAsync(
        string providerName,
        string providerId,
        CancellationToken cancellationToken = default) =>
        dbContext.Venues.SingleOrDefaultAsync(
            venue => venue.ExternalProviderName == providerName
                && venue.ExternalProviderId == providerId,
            cancellationToken);

    public async Task<IReadOnlyList<Venue>> GetByExternalProviderIdsAsync(
        string providerName,
        IEnumerable<string> providerIds,
        CancellationToken cancellationToken = default)
    {
        var ids = providerIds as IList<string> ?? providerIds.ToList();
        if (ids.Count == 0)
            return [];

        var results = new List<Venue>();
        foreach (var chunk in ids.Chunk(ProviderIdChunkSize))
        {
            var chunkIds = chunk.ToArray();
            var venues = await dbContext.Venues
                .Where(venue => venue.ExternalProviderName == providerName
                    && venue.ExternalProviderId != null
                    && chunkIds.Contains(venue.ExternalProviderId))
                .ToListAsync(cancellationToken);

            results.AddRange(venues);
        }

        return results;
    }

    public Task<Venue?> GetByIdIncludingDeletedAsync(VenueId id, CancellationToken cancellationToken = default) =>
        dbContext.Venues
            .IncludeSoftDeleted()
            .SingleOrDefaultAsync(venue => venue.Id == id, cancellationToken);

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
            var deletedIds = await dbContext.Venues
                .IncludeSoftDeleted()
                .Where(venue => venue.IsDeleted
                    && venue.ExternalProviderName == providerName
                    && venue.ExternalProviderId != null
                    && chunkIds.Contains(venue.ExternalProviderId))
                .Select(venue => venue.ExternalProviderId!)
                .ToListAsync(cancellationToken);

            results.UnionWith(deletedIds);
        }

        return results;
    }

    public async Task<IReadOnlyList<VenueId>> GetIdsByExternalProviderIdsAsync(
        string providerName,
        IEnumerable<string> providerIds,
        CancellationToken cancellationToken = default)
    {
        var ids = providerIds as IList<string> ?? providerIds.ToList();
        if (ids.Count == 0)
            return [];

        var results = new List<VenueId>();
        foreach (var chunk in ids.Chunk(ProviderIdChunkSize))
        {
            var chunkIds = chunk.ToArray();
            var venueIds = await dbContext.Venues
                .AsNoTracking()
                .Where(venue => venue.ExternalProviderName == providerName
                    && venue.ExternalProviderId != null
                    && chunkIds.Contains(venue.ExternalProviderId))
                .Select(venue => venue.Id)
                .ToListAsync(cancellationToken);

            results.AddRange(venueIds);
        }

        return results;
    }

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
