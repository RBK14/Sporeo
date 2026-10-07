using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.CancelFixture;

/// <summary>
/// Cancels a fixture regardless of the provider data and locks it from external synchronization.
/// Runs in an explicit transaction because the fixture's league is locked against concurrent synchronization.
/// Idempotent: cancelling an already cancelled fixture succeeds without further changes.
/// </summary>
/// <param name="FixtureId">The identifier of the fixture to cancel.</param>
public sealed record CancelFixtureCommand(FixtureId FixtureId) : ICommand, ITransactionalCommand;
