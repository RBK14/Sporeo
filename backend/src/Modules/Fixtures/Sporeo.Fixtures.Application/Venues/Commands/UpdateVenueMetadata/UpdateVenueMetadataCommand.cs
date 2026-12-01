// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueMetadata;

/// <summary>
/// Corrects the name of a venue and locks it from external synchronization. The location is set separately
/// (<see cref="UpdateVenueCoordinates.UpdateVenueCoordinatesCommand"/>).
/// Runs in an explicit transaction because the venue is locked against concurrent synchronization and geocoding.
/// Idempotent: repeating the request with the same data leaves the venue unchanged.
/// </summary>
/// <param name="VenueId">The identifier of the venue to update.</param>
/// <param name="Name">The display name of the venue.</param>
public sealed record UpdateVenueMetadataCommand(VenueId VenueId, string Name)
    : ICommand, ITransactionalCommand;
