// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Application.Common.ReadModels;
using Sporeo.Fixtures.Domain.Venues.Enums;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Venues.Queries.GetAdminVenueDetails;

/// <summary>
/// Full administrative view of a venue used to verify address and geocoding data.
/// </summary>
/// <param name="Id">The venue identifier.</param>
/// <param name="Name">The venue display name.</param>
/// <param name="Address">The full postal address, or <see langword="null"/> when not specified.</param>
/// <param name="Coordinates">The geographic coordinates, or <see langword="null"/> when not resolved.</param>
/// <param name="Geocoding">The outcome of the last geocoding attempt.</param>
/// <param name="ExternalProvider">The provider identity, or <see langword="null"/> for locally created venues.</param>
/// <param name="IsManuallyEdited">Indicates whether the venue is locked from synchronization by a manual edit.</param>
/// <param name="SyncState">The synchronization state derived from provider linkage and the manual-edit flag.</param>
/// <param name="FixturesCount">The number of non-deleted fixtures assigned to the venue.</param>
/// <param name="NextFixtureStartDate">The start date of the nearest upcoming non-deleted fixture at the venue, if any.</param>
/// <param name="Audit">Audit and soft-delete metadata.</param>
public sealed record AdminVenueDetailsReadModel(
    VenueId Id,
    string Name,
    AdminVenueAddressReadModel? Address,
    AdminVenueCoordinatesReadModel? Coordinates,
    AdminVenueGeocodingReadModel Geocoding,
    ExternalProviderReadModel? ExternalProvider,
    bool IsManuallyEdited,
    SyncState SyncState,
    int FixturesCount,
    DateTimeOffset? NextFixtureStartDate,
    AuditInfoReadModel Audit);

/// <summary>
/// Full postal address of a venue.
/// </summary>
/// <param name="Street">The street line, if specified.</param>
/// <param name="City">The city, if specified.</param>
/// <param name="Country">The country.</param>
public sealed record AdminVenueAddressReadModel(string? Street, string? City, string Country);

/// <summary>
/// Geographic coordinates of a venue.
/// </summary>
/// <param name="Latitude">The latitude in decimal degrees.</param>
/// <param name="Longitude">The longitude in decimal degrees.</param>
public sealed record AdminVenueCoordinatesReadModel(double Latitude, double Longitude);

/// <summary>
/// Outcome of resolving venue coordinates.
/// </summary>
/// <param name="Status">The geocoding status.</param>
/// <param name="ErrorCode">The error code reported by the last failed attempt, if any.</param>
/// <param name="LastAttemptOn">The date and time of the last geocoding attempt, if any.</param>
public sealed record AdminVenueGeocodingReadModel(
    GeocodingStatus Status,
    string? ErrorCode,
    DateTimeOffset? LastAttemptOn);
