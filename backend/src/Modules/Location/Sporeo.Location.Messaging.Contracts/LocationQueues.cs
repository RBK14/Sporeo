// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Location.Messaging.Contracts;

/// <summary>
/// Names of the broker queues owned by the Location service.
/// </summary>
public static class LocationQueues
{
    /// <summary>
    /// The queue that receives <see cref="Commands.GeocodeVenueIntegrationCommand"/>.
    /// </summary>
    public const string GeocodeVenue = "location-geocode-venue";
}
