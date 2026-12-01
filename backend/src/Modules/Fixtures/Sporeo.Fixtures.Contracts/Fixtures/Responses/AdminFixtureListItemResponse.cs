// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Contracts.Common;

namespace Sporeo.Fixtures.Contracts.Fixtures.Responses;

/// <summary>
/// Fixture summary returned to administrators, including provider linkage and audit metadata.
/// </summary>
/// <param name="Id">The fixture identifier.</param>
/// <param name="Name">The fixture display name.</param>
/// <param name="StartDate">The scheduled start date and time.</param>
/// <param name="Status">The current lifecycle status of the fixture.</param>
/// <param name="SportName">The display name of the fixture sport.</param>
/// <param name="LeagueName">The display name of the fixture league, if assigned.</param>
/// <param name="SeasonName">The display name of the fixture season, if assigned.</param>
/// <param name="VenueName">The display name of the fixture venue, if assigned.</param>
/// <param name="ExternalProvider">The provider identity, or null for locally created fixtures.</param>
/// <param name="IsManuallyEdited">Indicates whether the fixture is locked from synchronization by a manual edit.</param>
/// <param name="SyncState">The synchronization state (Synced, ManuallyLocked, LocalOnly).</param>
/// <param name="Audit">Audit and soft-delete metadata.</param>
public sealed record AdminFixtureListItemResponse(
    Guid Id,
    string Name,
    DateTimeOffset StartDate,
    string Status,
    string SportName,
    string? LeagueName,
    string? SeasonName,
    string? VenueName,
    ExternalProviderResponse? ExternalProvider,
    bool IsManuallyEdited,
    string SyncState,
    AuditInfoResponse Audit);
