using Sporeo.Fixtures.Application.Common.ReadModels;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Queries.Common;

/// <summary>
/// Optional filters applied when administrators search fixtures.
/// </summary>
/// <param name="SportId">When set, only fixtures for the specified sport are returned.</param>
/// <param name="LeagueId">When set, only fixtures for the specified league are returned.</param>
/// <param name="SeasonId">When set, only fixtures for the specified season are returned.</param>
/// <param name="VenueId">When set, only fixtures at the specified venue are returned.</param>
/// <param name="DateFrom">When set, only fixtures that start on or after this instant are returned.</param>
/// <param name="DateTo">When set, only fixtures that start on or before this instant are returned.</param>
/// <param name="Statuses">When non-empty, only fixtures in one of the specified statuses are returned.</param>
/// <param name="ExternalProviderName">When set, only fixtures whose provider name contains this text are returned. Matched exactly when <paramref name="ExternalProviderId"/> is also set.</param>
/// <param name="ExternalProviderId">When set, only the fixture with the specified provider identifier is returned. Requires <paramref name="ExternalProviderName"/>.</param>
/// <param name="IsManuallyEdited">When set, only fixtures with the matching manual-edit flag are returned.</param>
/// <param name="IncludeDeleted">When <see langword="true"/>, soft-deleted fixtures are included.</param>
/// <param name="SearchTerm">When set, only fixtures whose name contains this text are returned.</param>
/// <param name="SyncStates">When non-empty, only fixtures in one of the specified synchronization states are returned.</param>
public sealed record AdminFixtureFilters(
    SportId? SportId = null,
    LeagueId? LeagueId = null,
    SeasonId? SeasonId = null,
    VenueId? VenueId = null,
    DateTimeOffset? DateFrom = null,
    DateTimeOffset? DateTo = null,
    IReadOnlyCollection<FixtureStatus>? Statuses = null,
    string? ExternalProviderName = null,
    string? ExternalProviderId = null,
    bool? IsManuallyEdited = null,
    bool IncludeDeleted = false,
    string? SearchTerm = null,
    IReadOnlyCollection<SyncState>? SyncStates = null);
