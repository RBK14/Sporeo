// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Venues.Commands.RetryVenueGeocoding;

/// <summary>
/// Queues another geocoding attempt for the given venues through their domain events.
/// Runs in an explicit transaction because the venues are locked against concurrent synchronization and geocoding.
/// Idempotent per venue: unknown, deleted and already geocoded venues are skipped, and repeated attempts only
/// re-run the geocoding, which itself skips venues that got coordinates meanwhile.
/// </summary>
/// <param name="VenueIds">The venues to geocode again.</param>
public sealed record RetryVenueGeocodingCommand(IReadOnlyList<VenueId> VenueIds)
    : ICommand<RetryVenueGeocodingResultDto>, ITransactionalCommand;
