// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Location.Messaging.Contracts.Commands;

/// <summary>
/// Asks the Location service to resolve the location of a venue. Sent to <see cref="LocationQueues.GeocodeVenue"/>.
/// The outcome is published as <see cref="Events.VenueGeocodedIntegrationEvent"/> or
/// <see cref="Events.VenueGeocodingFailedIntegrationEvent"/>.
/// </summary>
/// <remarks>
/// Part of the contract between services: the namespace and the type name form the message type on the broker,
/// so renaming or moving this type breaks consumers that are already deployed.
/// </remarks>
/// <param name="VenueId">The identifier of the venue in the sending service.</param>
/// <param name="Name">The display name of the venue.</param>
/// <param name="Street">The street of the venue address, if known.</param>
/// <param name="City">The city of the venue address, if known.</param>
/// <param name="Country">The country of the venue address, if known.</param>
/// <param name="IgnoreCachedMiss">
/// Whether to query the geocoding provider again even when an earlier lookup of the same address found nothing;
/// set for retries requested by an administrator.
/// </param>
public sealed record GeocodeVenueIntegrationCommand(
    Guid VenueId,
    string Name,
    string? Street,
    string? City,
    string? Country,
    bool IgnoreCachedMiss);
