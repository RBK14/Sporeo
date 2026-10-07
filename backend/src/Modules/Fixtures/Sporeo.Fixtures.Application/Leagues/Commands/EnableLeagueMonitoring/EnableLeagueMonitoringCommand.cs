using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Leagues.ValueObjects;

namespace Sporeo.Fixtures.Application.Leagues.Commands.EnableLeagueMonitoring;

/// <summary>
/// Starts synchronizing fixtures of a league linked to an external provider and triggers its initial synchronization.
/// Runs in an explicit transaction because the league is locked against concurrent deletion, catalog updates and synchronization.
/// Idempotent: enabling a monitored league succeeds without triggering another initial synchronization.
/// </summary>
/// <param name="LeagueId">The identifier of the league.</param>
public sealed record EnableLeagueMonitoringCommand(LeagueId LeagueId) : ICommand, ITransactionalCommand;
