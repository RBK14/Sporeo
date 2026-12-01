// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Location.Messaging.Contracts.Events;

/// <summary>
/// Published when the Location service could not resolve the location of a venue and retrying would not help.
/// Technical failures are retried instead and, once the retries are exhausted, surface as a <c>Fault</c>
/// of the command.
/// </summary>
/// <remarks>
/// Part of the contract between services: the namespace and the type name form the message type on the broker,
/// so renaming or moving this type breaks consumers that are already deployed.
/// </remarks>
/// <param name="VenueId">The identifier of the venue taken from the command.</param>
/// <param name="Reason">Why the location could not be resolved.</param>
/// <param name="ErrorCode">The error code reported by the geocoding service.</param>
public sealed record VenueGeocodingFailedIntegrationEvent(
    Guid VenueId,
    GeocodingFailureReason Reason,
    string ErrorCode);
