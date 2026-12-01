// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Venues.Commands.CreateVenue;

/// <summary>
/// Creates a venue entered by an administrator. The venue is not linked to an external provider, so synchronization
/// never changes it. A venue created without coordinates is geocoded in the background.
/// </summary>
/// <param name="Name">The venue display name.</param>
/// <param name="Street">The street of the venue address, if known.</param>
/// <param name="City">The city of the venue address, if known.</param>
/// <param name="Country">The country of the venue address; when omitted, the venue has no address.</param>
/// <param name="Latitude">The latitude in degrees, between -90 and 90; given together with the longitude.</param>
/// <param name="Longitude">The longitude in degrees, between -180 and 180; given together with the latitude.</param>
public sealed record CreateVenueCommand(
    string Name,
    string? Street,
    string? City,
    string? Country,
    double? Latitude,
    double? Longitude) : ICommand<VenueId>;
