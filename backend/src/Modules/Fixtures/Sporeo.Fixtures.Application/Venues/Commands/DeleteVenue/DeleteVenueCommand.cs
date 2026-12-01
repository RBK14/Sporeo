// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Venues.Commands.DeleteVenue;

/// <summary>
/// Soft-deletes the venue and unassigns it from fixtures that have not taken place yet.
/// Runs in an explicit transaction because the venue is locked against concurrent synchronization.
/// Idempotent: deleting an already deleted venue succeeds without further changes.
/// </summary>
/// <param name="VenueId">The identifier of the venue to delete.</param>
public sealed record DeleteVenueCommand(VenueId VenueId) : ICommand, ITransactionalCommand;
