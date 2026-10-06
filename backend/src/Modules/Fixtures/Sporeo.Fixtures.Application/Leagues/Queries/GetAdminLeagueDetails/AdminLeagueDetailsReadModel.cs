using Sporeo.Fixtures.Application.Common.ReadModels;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagueDetails;

/// <summary>
/// Full administrative view of a league, including provider identity and all assigned seasons.
/// </summary>
/// <param name="Id">The league identifier.</param>
/// <param name="Name">The league display name.</param>
/// <param name="Country">The league country, if specified.</param>
/// <param name="Sport">The sport to which the league belongs.</param>
/// <param name="ExternalProvider">The provider identity, or <see langword="null"/> for locally created leagues.</param>
/// <param name="IsMonitored">Indicates whether the league is monitored by synchronization processes.</param>
/// <param name="IsManuallyEdited">Indicates whether the league is locked from synchronization by a manual edit.</param>
/// <param name="SyncState">The synchronization state derived from provider linkage and the manual-edit flag.</param>
/// <param name="Audit">Audit and soft-delete metadata.</param>
/// <param name="Seasons">All seasons assigned to the league, including soft-deleted ones, current season first.</param>
public sealed record AdminLeagueDetailsReadModel(
    LeagueId Id,
    string Name,
    string? Country,
    AdminLeagueSportReadModel Sport,
    ExternalProviderReadModel? ExternalProvider,
    bool IsMonitored,
    bool IsManuallyEdited,
    SyncState SyncState,
    AuditInfoReadModel Audit,
    IReadOnlyList<AdminLeagueSeasonReadModel> Seasons);

/// <summary>
/// Sport summary included in admin league details.
/// </summary>
/// <param name="Id">The sport identifier.</param>
/// <param name="Name">The sport display name.</param>
/// <param name="IsDeleted">Indicates whether the sport is soft-deleted.</param>
public sealed record AdminLeagueSportReadModel(SportId Id, string Name, bool IsDeleted);

/// <summary>
/// Season entry included in admin league details. Its status is described by <paramref name="IsCurrent"/> and the audit deletion flag.
/// </summary>
/// <param name="Id">The season identifier.</param>
/// <param name="Name">The season display name.</param>
/// <param name="IsCurrent">Indicates whether the season is the current season of the league.</param>
/// <param name="ExternalProvider">The provider identity, or <see langword="null"/> for locally created seasons.</param>
/// <param name="FixturesCount">The number of non-deleted fixtures assigned to the season.</param>
/// <param name="Audit">Audit and soft-delete metadata.</param>
public sealed record AdminLeagueSeasonReadModel(
    SeasonId Id,
    string Name,
    bool IsCurrent,
    ExternalProviderReadModel? ExternalProvider,
    int FixturesCount,
    AuditInfoReadModel Audit);
