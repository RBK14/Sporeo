// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Domain.Venues.Enums;

namespace Sporeo.Fixtures.Application.Venues.Queries.GetAdminVenues;

/// <summary>
/// Optional filters applied when administrators list venues.
/// </summary>
/// <param name="HasCoordinates">When <see langword="false"/>, only venues without coordinates are returned; when <see langword="true"/>, only venues with coordinates.</param>
/// <param name="GeocodingStatuses">When non-empty, only venues in one of the specified geocoding statuses are returned (e.g. <see cref="GeocodingStatus.NotFound"/> and <see cref="GeocodingStatus.Failed"/> for geocoding errors).</param>
/// <param name="IsManuallyEdited">When set, only venues with the matching manual-edit flag are returned.</param>
/// <param name="Country">When set, only venues in the specified country are returned.</param>
/// <param name="City">When set, only venues in the specified city are returned.</param>
/// <param name="IncludeDeleted">When <see langword="true"/>, soft-deleted venues are included.</param>
/// <param name="SearchTerm">When set, only venues whose name contains this text are returned.</param>
public sealed record AdminVenueFilters(
    bool? HasCoordinates = null,
    IReadOnlyCollection<GeocodingStatus>? GeocodingStatuses = null,
    bool? IsManuallyEdited = null,
    string? Country = null,
    string? City = null,
    bool IncludeDeleted = false,
    string? SearchTerm = null);
