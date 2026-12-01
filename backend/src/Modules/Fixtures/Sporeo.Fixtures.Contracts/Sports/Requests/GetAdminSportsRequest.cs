// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Sports.Requests;

/// <summary>
/// Query parameters for listing sports in the administration panel.
/// </summary>
/// <param name="PageNumber">1-based page index. Defaults to 1.</param>
/// <param name="PageSize">Number of sports returned per page. Defaults to 10.</param>
/// <param name="ProviderKey">When set, only sports of the provider with this key are returned (exact match; see <c>GET /api/v1/admin/providers</c>).</param>
/// <param name="IncludeDeleted">When <see langword="true"/>, soft-deleted sports are included. Defaults to <see langword="false"/>.</param>
/// <param name="SearchTerm">When set, only sports whose name contains this text are returned.</param>
public sealed record GetAdminSportsRequest(
    int PageNumber = 1,
    int PageSize = 10,
    string? ProviderKey = null,
    bool IncludeDeleted = false,
    string? SearchTerm = null);
