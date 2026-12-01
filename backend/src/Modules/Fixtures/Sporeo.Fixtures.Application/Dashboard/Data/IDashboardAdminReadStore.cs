// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Application.Dashboard.Queries.GetAdminDashboard;

namespace Sporeo.Fixtures.Application.Dashboard.Data;

/// <summary>
/// Read-model port for the administration panel dashboard aggregates.
/// </summary>
public interface IDashboardAdminReadStore
{
    /// <summary>
    /// Computes dashboard counters, the most recently changed fixtures and fixture counts per sport
    /// from non-deleted records in a single consistent read.
    /// </summary>
    Task<AdminDashboardReadModel> GetAdminDashboardAsync(
        int recentFixturesLimit,
        CancellationToken cancellationToken = default);
}
