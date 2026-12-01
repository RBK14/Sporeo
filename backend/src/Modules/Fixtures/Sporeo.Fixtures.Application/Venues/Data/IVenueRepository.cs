// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Domain.Venues;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Venues.Data;

/// <summary>
/// Persistence port for <see cref="Venue"/> aggregates.
/// Soft-deleted venues are excluded by the persistence layer; deletion is performed via <see cref="Venue.Delete"/>.
/// </summary>
public interface IVenueRepository
{
    /// <summary>
    /// Gets a venue by its identifier.
    /// </summary>
    /// <param name="id">The venue identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The venue when found; otherwise, <see langword="null"/>.</returns>
    Task<Venue?> GetByIdAsync(VenueId id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a venue by its identifier, including soft-deleted ones.
    /// </summary>
    /// <param name="id">The venue identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The venue when found, regardless of its deletion state; otherwise, <see langword="null"/>.</returns>
    Task<Venue?> GetByIdIncludingDeletedAsync(VenueId id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets non-deleted venues by their identifiers. Unknown identifiers are ignored.
    /// </summary>
    /// <param name="ids">The venue identifiers.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The matching venues.</returns>
    Task<IReadOnlyList<Venue>> GetByIdsAsync(
        IEnumerable<VenueId> ids,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the data needed to geocode a non-deleted venue, without tracking it.
    /// Sent to the Location service, which geocodes the venue asynchronously.
    /// </summary>
    /// <param name="id">The venue identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The geocoding input, or <see langword="null"/> when the venue does not exist or is deleted.</returns>
    Task<VenueGeocodingInput?> GetGeocodingInputAsync(VenueId id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Registers a new venue for persistence.
    /// </summary>
    /// <param name="venue">The venue to add.</param>
    void Add(Venue venue);
}
