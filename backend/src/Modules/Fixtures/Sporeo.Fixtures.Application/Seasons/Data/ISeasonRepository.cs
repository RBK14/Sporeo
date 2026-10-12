using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;

namespace Sporeo.Fixtures.Application.Seasons.Data;

/// <summary>
/// Persistence port for <see cref="Season"/> aggregates.
/// Soft-deleted seasons are excluded by the persistence layer; deletion is performed via <see cref="Season.Delete"/>.
/// </summary>
public interface ISeasonRepository
{
    /// <summary>
    /// Gets a season by its identifier.
    /// </summary>
    /// <param name="id">The season identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The season when found; otherwise, <see langword="null"/>.</returns>
    Task<Season?> GetByIdAsync(SeasonId id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a season by its external provider identity.
    /// </summary>
    /// <param name="providerName">The external provider name.</param>
    /// <param name="providerId">The identifier assigned by the external provider.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The season when found; otherwise, <see langword="null"/>.</returns>
    Task<Season?> GetByExternalProviderAsync(
        string providerName,
        string providerId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all seasons associated with a given league.
    /// </summary>
    /// <param name="leagueId"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    Task<List<Season>> GetByLeagueIdAsync(
        LeagueId leagueId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a season by its identifier, including soft-deleted ones.
    /// </summary>
    /// <param name="id">The season identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The season when found, regardless of its deletion state; otherwise, <see langword="null"/>.</returns>
    Task<Season?> GetByIdIncludingDeletedAsync(SeasonId id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the league of a season, including soft-deleted ones, without loading the season for modification.
    /// Used to lock the league before its seasons are loaded.
    /// </summary>
    /// <param name="id">The season identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The league identifier when the season exists; otherwise, <see langword="null"/>.</returns>
    Task<LeagueId?> GetLeagueIdIncludingDeletedAsync(SeasonId id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all non-deleted seasons that belong to any of the given leagues.
    /// </summary>
    /// <param name="leagueIds">The league identifiers.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The seasons of the leagues.</returns>
    Task<IReadOnlyList<Season>> GetByLeagueIdsAsync(
        IReadOnlyCollection<LeagueId> leagueIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the names of soft-deleted seasons of the given league.
    /// Used by synchronization to avoid re-creating seasons that were deleted on purpose.
    /// </summary>
    /// <param name="leagueId">The league identifier.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The distinct names of the deleted seasons.</returns>
    Task<IReadOnlySet<string>> GetDeletedNamesByLeagueIdAsync(
        LeagueId leagueId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Registers a new season for persistence.
    /// </summary>
    /// <param name="season">The season to add.</param>
    void Add(Season season);
}
