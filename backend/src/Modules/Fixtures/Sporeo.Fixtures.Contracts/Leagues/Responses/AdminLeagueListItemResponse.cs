// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Contracts.Common;

namespace Sporeo.Fixtures.Contracts.Leagues.Responses;

/// <summary>
/// League summary returned to administrators, including monitoring and synchronization flags.
/// </summary>
/// <param name="Id">The league identifier.</param>
/// <param name="Name">The league display name.</param>
/// <param name="Country">The league country, if specified.</param>
/// <param name="SportId">The sport identifier the league belongs to.</param>
/// <param name="SportName">The sport display name.</param>
/// <param name="ExternalProvider">The provider identity, or null for locally created leagues.</param>
/// <param name="IsMonitored">Indicates whether the league is monitored by synchronization processes.</param>
/// <param name="IsManuallyEdited">Indicates whether the league is locked from synchronization by a manual edit.</param>
/// <param name="SyncState">The synchronization state (Synced, ManuallyLocked, LocalOnly).</param>
/// <param name="CurrentSeasonName">The display name of the current, non-deleted season, if any.</param>
/// <param name="SeasonsCount">The number of non-deleted seasons assigned to the league.</param>
/// <param name="Audit">Audit and soft-delete metadata.</param>
public sealed record AdminLeagueListItemResponse(
    Guid Id,
    string Name,
    string? Country,
    Guid SportId,
    string SportName,
    ExternalProviderResponse? ExternalProvider,
    bool IsMonitored,
    bool IsManuallyEdited,
    string SyncState,
    string? CurrentSeasonName,
    int SeasonsCount,
    AuditInfoResponse Audit);
