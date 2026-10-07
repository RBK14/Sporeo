using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;

namespace Sporeo.Fixtures.Application.Leagues.Commands.DisableLeagueMonitoring;

/// <summary>
/// Stops synchronizing fixtures of a league.
/// Runs in an explicit transaction because the league is locked against concurrent deletion, catalog updates and synchronization.
/// Idempotent: disabling an unmonitored league succeeds without further changes.
/// </summary>
/// <param name="LeagueId">The identifier of the league.</param>
public sealed record DisableLeagueMonitoringCommand(LeagueId LeagueId) : ICommand, ITransactionalCommand;
