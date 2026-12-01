// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Application.Common.ReadModels;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagues;

/// <summary>
/// League summary returned to administrators, including monitoring and synchronization flags.
/// </summary>
/// <param name="Id">The league identifier.</param>
/// <param name="Name">The league display name.</param>
/// <param name="Country">The league country, if specified.</param>
/// <param name="SportId">The sport identifier the league belongs to.</param>
/// <param name="SportName">The sport display name.</param>
/// <param name="ExternalProvider">The provider identity, or <see langword="null"/> for locally created leagues.</param>
/// <param name="IsMonitored">Indicates whether the league is monitored by synchronization processes.</param>
/// <param name="IsManuallyEdited">Indicates whether the league is locked from synchronization by a manual edit.</param>
/// <param name="SyncState">The synchronization state derived from provider linkage and the manual-edit flag.</param>
/// <param name="CurrentSeasonName">The display name of the current, non-deleted season, if any.</param>
/// <param name="SeasonsCount">The number of non-deleted seasons assigned to the league.</param>
/// <param name="Audit">Audit and soft-delete metadata.</param>
public sealed record AdminLeagueListItemReadModel(
    LeagueId Id,
    string Name,
    string? Country,
    SportId SportId,
    string SportName,
    ExternalProviderReadModel? ExternalProvider,
    bool IsMonitored,
    bool IsManuallyEdited,
    SyncState SyncState,
    string? CurrentSeasonName,
    int SeasonsCount,
    AuditInfoReadModel Audit);
