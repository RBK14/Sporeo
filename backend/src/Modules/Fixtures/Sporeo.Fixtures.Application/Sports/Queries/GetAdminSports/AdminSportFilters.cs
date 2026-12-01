// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Application.Sports.Queries.GetAdminSports;

/// <summary>
/// Optional filters applied when administrators list sports.
/// </summary>
/// <param name="ProviderKey">When set, only sports of the provider with this key are returned (exact match).</param>
/// <param name="IncludeDeleted">When <see langword="true"/>, soft-deleted sports are included.</param>
/// <param name="SearchTerm">When set, only sports whose name contains this text are returned.</param>
public sealed record AdminSportFilters(
    string? ProviderKey = null,
    bool IncludeDeleted = false,
    string? SearchTerm = null);
