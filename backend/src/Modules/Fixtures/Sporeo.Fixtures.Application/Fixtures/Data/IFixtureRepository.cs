using Sporeo.Fixtures.Domain.Fixtures;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Data;

/// <summary>
/// Persistence port for <see cref="Fixture"/> aggregates.
/// Soft-deleted fixtures are excluded by the persistence layer; deletion is performed via <see cref="Fixture.Delete"/>.
/// </summary>
public interface IFixtureRepository
{
    /// <summary>
    /// Gets a fixture by its identifier.
    /// </summary>
    /// <param name="id">The fixture identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The fixture when found; otherwise, <see langword="null"/>.</returns>
    Task<Fixture?> GetByIdAsync(FixtureId id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a fixture by its external provider identity.
    /// </summary>
    /// <param name="providerName">The external provider name.</param>
    /// <param name="providerId">The identifier assigned by the external provider.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The fixture when found; otherwise, <see langword="null"/>.</returns>
    Task<Fixture?> GetByExternalProviderAsync(
        string providerName,
        string providerId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets fixtures matching the given external provider name and provider identifiers.
    /// </summary>
    /// <param name="providerName">The external provider name.</param>
    /// <param name="providerIds">The identifiers assigned by the external provider.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The matching fixtures. Missing identifiers are omitted.</returns>
    Task<IReadOnlyList<Fixture>> GetByExternalProviderIdsAsync(
        string providerName,
        IEnumerable<string> providerIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a fixture by its identifier, including soft-deleted ones.
    /// </summary>
    /// <param name="id">The fixture identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The fixture when found, regardless of its deletion state; otherwise, <see langword="null"/>.</returns>
    Task<Fixture?> GetByIdIncludingDeletedAsync(FixtureId id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the external provider identifiers, out of the given ones, that belong to soft-deleted fixtures.
    /// Used by synchronization to avoid re-creating fixtures that were deleted on purpose.
    /// </summary>
    /// <param name="providerName">The external provider name.</param>
    /// <param name="providerIds">The identifiers assigned by the external provider.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The provider identifiers of the deleted fixtures.</returns>
    Task<IReadOnlySet<string>> GetDeletedExternalProviderIdsAsync(
        string providerName,
        IEnumerable<string> providerIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all non-deleted fixtures that belong to the given sport.
    /// </summary>
    /// <param name="sportId">The sport identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The fixtures of the sport.</returns>
    Task<IReadOnlyList<Fixture>> GetBySportIdAsync(
        SportId sportId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all non-deleted fixtures that belong to any of the given leagues.
    /// </summary>
    /// <param name="leagueIds">The league identifiers.</param>
    /// <param name="excludingSportId">When set, fixtures of this sport are left out (already handled by the caller).</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The fixtures of the leagues.</returns>
    Task<IReadOnlyList<Fixture>> GetByLeagueIdsAsync(
        IReadOnlyCollection<LeagueId> leagueIds,
        SportId? excludingSportId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all non-deleted fixtures that belong to any of the given seasons.
    /// </summary>
    /// <param name="seasonIds">The season identifiers.</param>
    /// <param name="excludingSportId">When set, fixtures of this sport are left out (already handled by the caller).</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The fixtures of the seasons.</returns>
    Task<IReadOnlyList<Fixture>> GetBySeasonIdsAsync(
        IReadOnlyCollection<SeasonId> seasonIds,
        SportId? excludingSportId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets non-deleted fixtures assigned to the given venue that have not taken place yet:
    /// scheduled fixtures starting after <paramref name="now"/> and all postponed fixtures.
    /// </summary>
    /// <param name="venueId">The venue identifier.</param>
    /// <param name="now">The current point in time.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The upcoming fixtures at the venue.</returns>
    Task<IReadOnlyList<Fixture>> GetUpcomingByVenueIdAsync(
        VenueId venueId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the league and venue a fixture belongs to, including soft-deleted fixtures, without tracking it.
    /// Used to lock the fixture's catalog entries before the fixture is loaded for modification.
    /// </summary>
    /// <param name="id">The fixture identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The lock targets, or <see langword="null"/> when the fixture does not exist.</returns>
    Task<FixtureLockTargets?> GetLockTargetsAsync(FixtureId id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Registers a new fixture for persistence.
    /// </summary>
    /// <param name="fixture">The fixture to add.</param>
    void Add(Fixture fixture);
}
