// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Data;

/// <summary>
/// The aggregates a fixture belongs to, read before the fixture is locked and loaded for modification.
/// </summary>
/// <param name="LeagueId">The league of the fixture, if any; synchronization locks fixtures through it.</param>
/// <param name="VenueId">The venue currently assigned to the fixture, if any.</param>
public sealed record FixtureLockTargets(LeagueId? LeagueId, VenueId? VenueId);
