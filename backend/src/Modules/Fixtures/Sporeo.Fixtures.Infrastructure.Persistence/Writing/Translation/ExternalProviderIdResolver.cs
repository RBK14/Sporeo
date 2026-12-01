// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.EntityFrameworkCore;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.QueryFilters;
using Sporeo.Fixtures.Application.Fixtures.Abstractions;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing.Translation;

/// <summary>
/// Resolves provider identifiers against the provider identity stored on fixtures and venues.
/// Uses the scoped <see cref="FixturesDbContext"/>, so lookups run inside the caller's transaction.
/// </summary>
internal sealed class ExternalProviderIdResolver(FixturesDbContext dbContext) : IExternalProviderIdResolver
{
    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, ResolvedId<FixtureId>>> ResolveFixturesAsync(
        ExternalProviderKey providerKey,
        IEnumerable<string> providerIds,
        CancellationToken cancellationToken = default)
    {
        var ids = Distinct(providerIds);
        if (ids.Length == 0)
            return new Dictionary<string, ResolvedId<FixtureId>>();

        var rows = await dbContext.Fixtures
            .IncludeSoftDeleted()
            .AsNoTracking()
            .Where(fixture => fixture.ExternalProviderKey == providerKey
                && fixture.ExternalProviderId != null
                && ids.Contains(fixture.ExternalProviderId))
            .Select(fixture => new { ProviderId = fixture.ExternalProviderId!, fixture.Id, fixture.IsDeleted })
            .ToListAsync(cancellationToken);

        return ToResolved(rows.Select(row => (row.ProviderId, row.Id, row.IsDeleted)));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, ResolvedId<VenueId>>> ResolveVenuesAsync(
        ExternalProviderKey providerKey,
        IEnumerable<string> providerIds,
        CancellationToken cancellationToken = default)
    {
        var ids = Distinct(providerIds);
        if (ids.Length == 0)
            return new Dictionary<string, ResolvedId<VenueId>>();

        var rows = await dbContext.Venues
            .IncludeSoftDeleted()
            .AsNoTracking()
            .Where(venue => venue.ExternalProviderKey == providerKey
                && venue.ExternalProviderId != null
                && ids.Contains(venue.ExternalProviderId))
            .Select(venue => new { ProviderId = venue.ExternalProviderId!, venue.Id, venue.IsDeleted })
            .ToListAsync(cancellationToken);

        return ToResolved(rows.Select(row => (row.ProviderId, row.Id, row.IsDeleted)));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<VenueNameCandidate>> ResolveVenuesByNameAsync(
        ExternalProviderKey providerKey,
        IEnumerable<string> names,
        CancellationToken cancellationToken = default)
    {
        var normalized = names
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim().ToLowerInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (normalized.Length == 0)
            return [];

        return await dbContext.Venues
            .IncludeSoftDeleted()
            .AsNoTracking()
            .Where(venue => venue.ExternalProviderKey == providerKey
                && venue.ExternalProviderId != null
                && normalized.Contains(venue.Name.Trim().ToLower()))
            .Select(venue => new VenueNameCandidate(
                venue.Id,
                venue.ExternalProviderId!,
                venue.Name,
                venue.Address == null ? null : venue.Address.Country,
                venue.IsDeleted))
            .ToListAsync(cancellationToken);
    }

    private static string[] Distinct(IEnumerable<string> providerIds) =>
        providerIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

    // A provider identifier is unique among active rows only, so it may also match deleted copies.
    // The active row wins; an identifier resolves as deleted only when every match is deleted.
    private static Dictionary<string, ResolvedId<TId>> ToResolved<TId>(
        IEnumerable<(string ProviderId, TId Id, bool IsDeleted)> rows) =>
        rows
            .GroupBy(row => row.ProviderId, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group =>
                {
                    var match = group.OrderBy(row => row.IsDeleted).First();
                    return new ResolvedId<TId>(match.Id, match.IsDeleted);
                },
                StringComparer.Ordinal);
}
