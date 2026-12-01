// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Application.Leagues.Queries.GetAdminLeagues;

/// <summary>
/// Optional filters applied when administrators list leagues.
/// </summary>
/// <param name="SportId">When set, only leagues for the specified sport are returned.</param>
/// <param name="IsMonitored">When set, only leagues with the matching monitoring flag are returned.</param>
/// <param name="IsManuallyEdited">When set, only leagues with the matching manual-edit flag are returned.</param>
/// <param name="ProviderKey">When set, only leagues of the provider with this key are returned (exact match).</param>
/// <param name="IncludeDeleted">When <see langword="true"/>, soft-deleted leagues are included.</param>
/// <param name="SearchTerm">When set, only leagues whose name contains this text are returned.</param>
public sealed record AdminLeagueFilters(
    SportId? SportId = null,
    bool? IsMonitored = null,
    bool? IsManuallyEdited = null,
    string? ProviderKey = null,
    bool IncludeDeleted = false,
    string? SearchTerm = null);
