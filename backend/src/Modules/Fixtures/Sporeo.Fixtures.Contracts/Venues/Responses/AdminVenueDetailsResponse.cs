// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Contracts.Common;

namespace Sporeo.Fixtures.Contracts.Venues.Responses;

/// <summary>
/// Full administrative view of a venue used to verify address and geocoding data.
/// </summary>
/// <param name="Id">The venue identifier.</param>
/// <param name="Name">The venue display name.</param>
/// <param name="Address">The full postal address, or null when not specified.</param>
/// <param name="Coordinates">The geographic coordinates, or null when not resolved.</param>
/// <param name="Geocoding">The outcome of the last geocoding attempt.</param>
/// <param name="ExternalProvider">The provider identity, or null for locally created venues.</param>
/// <param name="IsManuallyEdited">Indicates whether the venue is locked from synchronization by a manual edit.</param>
/// <param name="SyncState">The synchronization state (Synced, ManuallyLocked, LocalOnly).</param>
/// <param name="FixturesCount">The number of non-deleted fixtures assigned to the venue.</param>
/// <param name="NextFixtureStartDate">The start date of the nearest upcoming non-deleted fixture at the venue, if any.</param>
/// <param name="Audit">Audit and soft-delete metadata.</param>
public sealed record AdminVenueDetailsResponse(
    Guid Id,
    string Name,
    AdminVenueAddressResponse? Address,
    AdminVenueCoordinatesResponse? Coordinates,
    AdminVenueGeocodingResponse Geocoding,
    ExternalProviderResponse? ExternalProvider,
    bool IsManuallyEdited,
    string SyncState,
    int FixturesCount,
    DateTimeOffset? NextFixtureStartDate,
    AuditInfoResponse Audit);

/// <summary>
/// Full postal address of a venue.
/// </summary>
/// <param name="Street">The street line, if specified.</param>
/// <param name="City">The city, if specified.</param>
/// <param name="Country">The country.</param>
public sealed record AdminVenueAddressResponse(string? Street, string? City, string Country);

/// <summary>
/// Geographic coordinates of a venue.
/// </summary>
/// <param name="Latitude">The latitude in decimal degrees.</param>
/// <param name="Longitude">The longitude in decimal degrees.</param>
public sealed record AdminVenueCoordinatesResponse(double Latitude, double Longitude);

/// <summary>
/// Outcome of resolving venue coordinates.
/// </summary>
/// <param name="Status">The geocoding status (Pending, Resolved, NotFound, Failed).</param>
/// <param name="ErrorCode">The error code reported by the last failed attempt, if any.</param>
/// <param name="LastAttemptOn">The date and time of the last geocoding attempt, if any.</param>
public sealed record AdminVenueGeocodingResponse(
    string Status,
    string? ErrorCode,
    DateTimeOffset? LastAttemptOn);
