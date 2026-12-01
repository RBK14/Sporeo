// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Venues.Commands.UpdateVenueCoordinates;

/// <summary>
/// Sets the coordinates and address of a venue entered by an administrator (for example when geocoding found nothing)
/// and locks the venue from external synchronization. The manually entered location replaces the current one as a whole.
/// Runs in an explicit transaction because the venue is locked against concurrent synchronization and geocoding.
/// Idempotent: repeating the request with the same data leaves the venue unchanged.
/// </summary>
/// <param name="VenueId">The identifier of the venue to update.</param>
/// <param name="Latitude">The latitude in degrees, between -90 and 90.</param>
/// <param name="Longitude">The longitude in degrees, between -180 and 180.</param>
/// <param name="Street">The street of the venue address, if known.</param>
/// <param name="City">The city of the venue address, if known.</param>
/// <param name="Country">The country of the venue address; when omitted, the venue has no address.</param>
public sealed record UpdateVenueCoordinatesCommand(
    VenueId VenueId,
    double Latitude,
    double Longitude,
    string? Street,
    string? City,
    string? Country)
    : ICommand, ITransactionalCommand;
