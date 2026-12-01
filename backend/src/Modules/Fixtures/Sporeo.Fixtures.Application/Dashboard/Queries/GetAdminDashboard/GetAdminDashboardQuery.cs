// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;

namespace Sporeo.Fixtures.Application.Dashboard.Queries.GetAdminDashboard;

/// <summary>
/// Query that retrieves the aggregated data shown on the administration panel dashboard.
/// </summary>
/// <param name="RecentFixturesLimit">The number of most recently changed fixtures to return.</param>
public sealed record GetAdminDashboardQuery(
    int RecentFixturesLimit = GetAdminDashboardQuery.DefaultRecentFixturesLimit) : IQuery<AdminDashboardReadModel>
{
    /// <summary>
    /// The number of recently changed fixtures returned when the caller does not specify one.
    /// </summary>
    public const int DefaultRecentFixturesLimit = 6;
}
