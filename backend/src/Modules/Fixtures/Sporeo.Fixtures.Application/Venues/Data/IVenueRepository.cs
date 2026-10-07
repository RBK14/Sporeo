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
    /// Gets a venue by its external provider identity.
    /// </summary>
    /// <param name="providerName">The external provider name.</param>
    /// <param name="providerId">The identifier assigned by the external provider.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The venue when found; otherwise, <see langword="null"/>.</returns>
    Task<Venue?> GetByExternalProviderAsync(
        string providerName,
        string providerId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets venues matching the given external provider name and provider identifiers.
    /// </summary>
    /// <param name="providerName">The external provider name.</param>
    /// <param name="providerIds">The identifiers assigned by the external provider.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The matching venues. Missing identifiers are omitted.</returns>
    Task<IReadOnlyList<Venue>> GetByExternalProviderIdsAsync(
        string providerName,
        IEnumerable<string> providerIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a venue by its identifier, including soft-deleted ones.
    /// </summary>
    /// <param name="id">The venue identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The venue when found, regardless of its deletion state; otherwise, <see langword="null"/>.</returns>
    Task<Venue?> GetByIdIncludingDeletedAsync(VenueId id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the external provider identifiers, out of the given ones, that belong to soft-deleted venues.
    /// Used by synchronization to avoid re-creating venues that were deleted on purpose.
    /// </summary>
    /// <param name="providerName">The external provider name.</param>
    /// <param name="providerIds">The identifiers assigned by the external provider.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The provider identifiers of the deleted venues.</returns>
    Task<IReadOnlySet<string>> GetDeletedExternalProviderIdsAsync(
        string providerName,
        IEnumerable<string> providerIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the identifiers of non-deleted venues matching the given provider identifiers, without tracking them.
    /// Used to lock venues before they are loaded for modification.
    /// </summary>
    /// <param name="providerName">The external provider name.</param>
    /// <param name="providerIds">The identifiers assigned by the external provider.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The identifiers of the matching venues.</returns>
    Task<IReadOnlyList<VenueId>> GetIdsByExternalProviderIdsAsync(
        string providerName,
        IEnumerable<string> providerIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Registers a new venue for persistence.
    /// </summary>
    /// <param name="venue">The venue to add.</param>
    void Add(Venue venue);
}
