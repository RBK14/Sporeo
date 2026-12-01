// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Application.Common.ReadModels;
using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtures;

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
/// <param name="ExternalProvider">The provider identity, or <see langword="null"/> for locally created fixtures.</param>
/// <param name="IsManuallyEdited">Indicates whether the fixture is locked from synchronization by a manual edit.</param>
/// <param name="SyncState">The synchronization state derived from provider linkage and the manual-edit flag.</param>
/// <param name="Audit">Audit and soft-delete metadata.</param>
public sealed record AdminFixtureListItemReadModel(
    FixtureId Id,
    string Name,
    DateTimeOffset StartDate,
    FixtureStatus Status,
    string SportName,
    string? LeagueName,
    string? SeasonName,
    string? VenueName,
    ExternalProviderReadModel? ExternalProvider,
    bool IsManuallyEdited,
    SyncState SyncState,
    AuditInfoReadModel Audit);
