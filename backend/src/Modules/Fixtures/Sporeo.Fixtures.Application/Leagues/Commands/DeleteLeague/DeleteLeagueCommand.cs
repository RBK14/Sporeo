using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;

namespace Sporeo.Fixtures.Application.Leagues.Commands.DeleteLeague;

/// <summary>
/// Soft-deletes the league together with its seasons and fixtures.
/// Idempotent: deleting an already deleted league succeeds without further changes.
/// </summary>
/// <param name="LeagueId">The identifier of the league to delete.</param>
public sealed record DeleteLeagueCommand(LeagueId LeagueId) : ICommand;
