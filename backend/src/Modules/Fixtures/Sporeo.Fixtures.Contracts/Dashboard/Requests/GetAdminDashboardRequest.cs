// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Dashboard.Requests;

/// <summary>
/// Query parameters for the administration panel dashboard.
/// </summary>
/// <param name="RecentFixturesLimit">Number of most recently changed fixtures returned (1-20). Defaults to 6.</param>
public sealed record GetAdminDashboardRequest(int? RecentFixturesLimit = null);
