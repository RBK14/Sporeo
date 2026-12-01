// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Venues.Commands.UnlockVenueForSync;

/// <summary>
/// Clears the manual-edit flag of a venue, so background synchronization applies provider data to it again.
/// Runs in an explicit transaction because the venue is locked against concurrent synchronization.
/// Idempotent: unlocking a venue that is not locked succeeds without further changes.
/// </summary>
/// <param name="VenueId">The identifier of the venue to unlock.</param>
public sealed record UnlockVenueForSyncCommand(VenueId VenueId) : ICommand, ITransactionalCommand;
