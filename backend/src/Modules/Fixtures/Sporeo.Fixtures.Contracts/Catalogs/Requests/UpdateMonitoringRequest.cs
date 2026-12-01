// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Catalogs.Requests;

public sealed record UpdateMonitoringRequest(IReadOnlyList<UpdateMonitoringSportRequest> Sports);

public sealed record UpdateMonitoringSportRequest(
    Guid? Id,
    string ProviderId,
    string ProviderKey,
    IReadOnlyList<UpdateMonitoringLeagueRequest> Leagues);

public sealed record UpdateMonitoringLeagueRequest(
    Guid? Id,
    string ProviderId,
    string ProviderKey,
    bool IsMonitored);
