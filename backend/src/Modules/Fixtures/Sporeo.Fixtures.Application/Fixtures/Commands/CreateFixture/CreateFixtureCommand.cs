// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;
using Sporeo.Fixtures.Domain.Seasons.ValueObjects;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.CreateFixture;

/// <summary>
/// Creates a fixture manually in the administration panel. The fixture has no provider, so synchronization never changes it.
/// Runs in an explicit transaction because its sport, league and venue are locked, so none of them can be deleted
/// (cascading to their fixtures) while the fixture is being created.
/// </summary>
/// <param name="SportId">The sport to which the fixture belongs.</param>
/// <param name="LeagueId">The league to which the fixture belongs, if any. Must belong to the sport.</param>
/// <param name="SeasonId">The season to which the fixture belongs, if any. Requires the league and must belong to it.</param>
/// <param name="Name">The display name of the fixture.</param>
/// <param name="StartDate">The scheduled start date and time.</param>
/// <param name="VenueId">The venue where the fixture takes place, if any.</param>
public sealed record CreateFixtureCommand(
    SportId SportId,
    LeagueId? LeagueId,
    SeasonId? SeasonId,
    string Name,
    DateTimeOffset StartDate,
    VenueId? VenueId) : ICommand<FixtureId>, ITransactionalCommand;
