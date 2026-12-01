// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Fixtures.Requests;

/// <summary>
/// Request body for creating a fixture manually. The fixture has no provider, so synchronization never changes it.
/// </summary>
/// <param name="SportId">The sport to which the fixture belongs; required.</param>
/// <param name="LeagueId">The league to which the fixture belongs, if any. Must belong to the sport.</param>
/// <param name="SeasonId">The season to which the fixture belongs, if any. Requires <paramref name="LeagueId"/> and must belong to that league.</param>
/// <param name="Name">The display name of the fixture.</param>
/// <param name="StartDate">The scheduled start date and time; required.</param>
/// <param name="VenueId">The venue where the fixture takes place, if any.</param>
public sealed record CreateFixtureRequest(
    Guid? SportId,
    Guid? LeagueId,
    Guid? SeasonId,
    string Name,
    DateTimeOffset? StartDate,
    Guid? VenueId);
