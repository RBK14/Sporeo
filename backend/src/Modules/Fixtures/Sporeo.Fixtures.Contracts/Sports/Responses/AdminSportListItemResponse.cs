// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Contracts.Common;

namespace Sporeo.Fixtures.Contracts.Sports.Responses;

/// <summary>
/// Sport summary returned to administrators, including provider identity and league statistics.
/// </summary>
/// <param name="Id">The sport identifier.</param>
/// <param name="Name">The sport display name.</param>
/// <param name="ExternalProvider">The provider identity, or null for locally created sports.</param>
/// <param name="LeaguesCount">The number of non-deleted leagues assigned to the sport; for a deleted sport, all its leagues (deleted with it).</param>
/// <param name="MonitoredLeaguesCount">The number of non-deleted, monitored leagues assigned to the sport.</param>
/// <param name="Audit">Audit and soft-delete metadata.</param>
public sealed record AdminSportListItemResponse(
    Guid Id,
    string Name,
    ExternalProviderResponse? ExternalProvider,
    int LeaguesCount,
    int MonitoredLeaguesCount,
    AuditInfoResponse Audit);
