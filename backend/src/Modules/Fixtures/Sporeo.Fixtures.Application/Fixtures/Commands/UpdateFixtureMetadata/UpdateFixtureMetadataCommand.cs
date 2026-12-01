// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.UpdateFixtureMetadata;

/// <summary>
/// Corrects the name, start date and venue of a fixture and locks it from external synchronization.
/// The manually entered values replace the current ones as a whole.
/// Runs in an explicit transaction because the fixture's league and venues are locked against concurrent synchronization.
/// Idempotent: repeating the request with the same data leaves the fixture unchanged.
/// </summary>
/// <param name="FixtureId">The identifier of the fixture to update.</param>
/// <param name="Name">The display name of the fixture.</param>
/// <param name="StartDate">The scheduled start date and time.</param>
/// <param name="VenueId">The venue where the fixture takes place, or <see langword="null"/> to remove the venue.</param>
public sealed record UpdateFixtureMetadataCommand(
    FixtureId FixtureId,
    string Name,
    DateTimeOffset StartDate,
    VenueId? VenueId)
    : ICommand, ITransactionalCommand;
