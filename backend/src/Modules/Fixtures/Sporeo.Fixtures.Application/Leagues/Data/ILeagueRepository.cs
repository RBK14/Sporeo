using Sporeo.Fixtures.Domain.Leagues;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Application.Leagues.Data;

/// <summary>
/// Persistence port for <see cref="League"/> aggregates.
/// Soft-deleted leagues are excluded by the persistence layer; deletion is performed via <see cref="League.Delete"/>.
/// </summary>
public interface ILeagueRepository
{
    /// <summary>
    /// Gets a league by its identifier.
    /// </summary>
    /// <param name="id">The league identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The league when found; otherwise, <see langword="null"/>.</returns>
    Task<League?> GetByIdAsync(LeagueId id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a league by its external provider identity.
    /// </summary>
    /// <param name="providerName">The external provider name.</param>
    /// <param name="providerId">The identifier assigned by the external provider.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The league when found; otherwise, <see langword="null"/>.</returns>
    Task<League?> GetByExternalProviderAsync(
        string providerName,
        string providerId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets leagues matching the given external provider name and provider identifiers.
    /// </summary>
    /// <param name="providerName">The external provider name.</param>
    /// <param name="providerIds">The identifiers assigned by the external provider.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The matching leagues. Missing identifiers are omitted.</returns>
    Task<IReadOnlyList<League>> GetByExternalProviderIdsAsync(
        string providerName,
        IEnumerable<string> providerIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets leagues matching the given identifiers.
    /// </summary>
    /// <param name="ids">The league identifiers.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The matching leagues. Missing identifiers are omitted.</returns>
    Task<IReadOnlyList<League>> GetByIdsAsync(
        IEnumerable<LeagueId> ids,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a league by its identifier, including soft-deleted ones.
    /// </summary>
    /// <param name="id">The league identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The league when found, regardless of its deletion state; otherwise, <see langword="null"/>.</returns>
    Task<League?> GetByIdIncludingDeletedAsync(LeagueId id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all non-deleted leagues that belong to the given sport.
    /// </summary>
    /// <param name="sportId">The sport identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The leagues of the sport.</returns>
    Task<IReadOnlyList<League>> GetBySportIdAsync(
        SportId sportId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets which of the given leagues are soft-deleted, reading the current database state without tracking.
    /// </summary>
    /// <param name="ids">The league identifiers to check.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The identifiers of the deleted leagues.</returns>
    Task<IReadOnlyList<LeagueId>> GetDeletedIdsAsync(
        IEnumerable<LeagueId> ids,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Registers a new league for persistence.
    /// </summary>
    /// <param name="league">The league to add.</param>
    void Add(League league);
}
