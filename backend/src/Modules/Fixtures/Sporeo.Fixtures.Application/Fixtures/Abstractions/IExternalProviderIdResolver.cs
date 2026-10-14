using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;
using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Application.Fixtures.Abstractions;

/// <summary>
/// Internal identifier matched to a provider identifier, with the deletion state of the resource.
/// </summary>
/// <typeparam name="TId">The internal identifier type.</typeparam>
/// <param name="Id">The internal identifier.</param>
/// <param name="IsDeleted">Whether the resource is soft-deleted.</param>
public sealed record ResolvedId<TId>(TId Id, bool IsDeleted);

/// <summary>
/// Inbound translation layer: maps identifiers received from an external provider to internal identifiers.
/// </summary>
/// <remarks>
/// Read-only and untracked. It never creates provider identities: those are written together with the
/// resource when synchronization creates it. Runs on the caller's unit of work, so it sees the same transaction.
/// </remarks>
public interface IExternalProviderIdResolver
{
    /// <summary>
    /// Resolves provider fixture identifiers, including soft-deleted fixtures.
    /// </summary>
    /// <param name="providerKey">The key of the external provider.</param>
    /// <param name="providerIds">The fixture identifiers assigned by the provider.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>Resolved fixtures keyed by provider identifier. Unknown identifiers are omitted.</returns>
    Task<IReadOnlyDictionary<string, ResolvedId<FixtureId>>> ResolveFixturesAsync(
        ExternalProviderKey providerKey,
        IEnumerable<string> providerIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Resolves provider venue identifiers, including soft-deleted venues.
    /// </summary>
    /// <param name="providerKey">The key of the external provider.</param>
    /// <param name="providerIds">The venue identifiers assigned by the provider.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>Resolved venues keyed by provider identifier. Unknown identifiers are omitted.</returns>
    Task<IReadOnlyDictionary<string, ResolvedId<VenueId>>> ResolveVenuesAsync(
        ExternalProviderKey providerKey,
        IEnumerable<string> providerIds,
        CancellationToken cancellationToken = default);
}
