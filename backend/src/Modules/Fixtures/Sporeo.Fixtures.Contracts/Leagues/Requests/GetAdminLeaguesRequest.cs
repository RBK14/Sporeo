// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Leagues.Requests;

/// <summary>
/// Query parameters for listing leagues in the administration panel.
/// </summary>
/// <param name="PageNumber">1-based page index. Defaults to 1.</param>
/// <param name="PageSize">Number of leagues returned per page. Defaults to 10.</param>
/// <param name="SportId">When set, only leagues for the specified sport are returned.</param>
/// <param name="IsMonitored">When set, only leagues with the matching monitoring flag are returned.</param>
/// <param name="IsManuallyEdited">When set, only leagues with the matching manual-edit flag are returned.</param>
/// <param name="ProviderKey">When set, only leagues of the provider with this key are returned (exact match; see <c>GET /api/v1/admin/providers</c>).</param>
/// <param name="IncludeDeleted">When <see langword="true"/>, soft-deleted leagues are included. Defaults to <see langword="false"/>.</param>
/// <param name="SearchTerm">When set, only leagues whose name contains this text are returned.</param>
public sealed record GetAdminLeaguesRequest(
    int PageNumber = 1,
    int PageSize = 10,
    Guid? SportId = null,
    bool? IsMonitored = null,
    bool? IsManuallyEdited = null,
    string? ProviderKey = null,
    bool IncludeDeleted = false,
    string? SearchTerm = null);
