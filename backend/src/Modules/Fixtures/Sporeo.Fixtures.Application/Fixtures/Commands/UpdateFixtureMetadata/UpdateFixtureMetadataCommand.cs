using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.UpdateFixtureMetadata;

/// <summary>
/// Corrects the name, start date and venue of a fixture and locks it from external synchronization.
/// Runs in an explicit transaction because the fixture's league and venues are locked against concurrent synchronization.
/// Idempotent: repeating the request with the same data leaves the fixture unchanged.
/// </summary>
/// <param name="FixtureId">The identifier of the fixture to update.</param>
/// <param name="Metadata">The manually entered fixture data.</param>
public sealed record UpdateFixtureMetadataCommand(FixtureId FixtureId, UpdateFixtureMetadataDto Metadata)
    : ICommand, ITransactionalCommand;
