// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Domain.Fixtures.Enums;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Queries.Common;

/// <summary>
/// Optional filters applied when listing fixtures.
/// </summary>
/// <param name="SportId">When set, only fixtures for the specified sport are returned.</param>
/// <param name="LeagueId">When set, only fixtures for the specified league are returned.</param>
/// <param name="DateFrom">When set, only fixtures that start on or after this instant are returned.</param>
/// <param name="DateTo">When set, only fixtures that start on or before this instant are returned.</param>
/// <param name="Statuses">When non-empty, only fixtures in one of the specified statuses are returned.</param>
public sealed record FixtureFilters(
    SportId? SportId = null,
    LeagueId? LeagueId = null,
    DateTimeOffset? DateFrom = null,
    DateTimeOffset? DateTo = null,
    IReadOnlyCollection<FixtureStatus>? Statuses = null);
