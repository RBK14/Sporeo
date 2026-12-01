// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Application.Common.ReadModels;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Application.Sports.Queries.GetAdminSportDetails;

/// <summary>
/// Full administrative view of a sport, including provider identity and league statistics.
/// </summary>
/// <param name="Id">The sport identifier.</param>
/// <param name="Name">The sport display name.</param>
/// <param name="ExternalProvider">The provider identity, or <see langword="null"/> for locally created sports.</param>
/// <param name="LeaguesCount">The number of non-deleted leagues assigned to the sport; for a deleted sport, all its leagues (deleted with it).</param>
/// <param name="MonitoredLeaguesCount">The number of non-deleted, monitored leagues assigned to the sport.</param>
/// <param name="Audit">Audit and soft-delete metadata.</param>
public sealed record AdminSportDetailsReadModel(
    SportId Id,
    string Name,
    ExternalProviderReadModel? ExternalProvider,
    int LeaguesCount,
    int MonitoredLeaguesCount,
    AuditInfoReadModel Audit);
