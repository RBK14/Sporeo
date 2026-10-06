using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.DeleteFixture;

/// <summary>
/// Soft-deletes a single fixture without cascading.
/// Idempotent: deleting an already deleted fixture succeeds without further changes.
/// </summary>
/// <param name="FixtureId">The identifier of the fixture to delete.</param>
public sealed record DeleteFixtureCommand(FixtureId FixtureId) : ICommand;
