// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Venues.Requests;

/// <summary>
/// Query parameters for listing venues in the administration panel.
/// </summary>
/// <param name="PageNumber">1-based page index. Defaults to 1.</param>
/// <param name="PageSize">Number of venues returned per page. Defaults to 10.</param>
/// <param name="HasCoordinates">When <see langword="false"/>, only venues without coordinates are returned; when <see langword="true"/>, only venues with coordinates.</param>
/// <param name="GeocodingStatuses">When non-empty, only venues in one of the specified geocoding statuses are returned (Pending, Resolved, NotFound, Failed). Accepts repeated parameters and comma-separated lists.</param>
/// <param name="IsManuallyEdited">When set, only venues with the matching manual-edit flag are returned.</param>
/// <param name="Country">When set, only venues in the specified country are returned.</param>
/// <param name="City">When set, only venues in the specified city are returned.</param>
/// <param name="IncludeDeleted">When <see langword="true"/>, soft-deleted venues are included. Defaults to <see langword="false"/>.</param>
/// <param name="SearchTerm">When set, only venues whose name contains this text are returned.</param>
public sealed record GetAdminVenuesRequest(
    int PageNumber = 1,
    int PageSize = 10,
    bool? HasCoordinates = null,
    string[]? GeocodingStatuses = null,
    bool? IsManuallyEdited = null,
    string? Country = null,
    string? City = null,
    bool IncludeDeleted = false,
    string? SearchTerm = null);
