// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Contracts.Common;

namespace Sporeo.Fixtures.Contracts.Venues.Responses;

/// <summary>
/// Venue summary returned to administrators, including location quality and geocoding outcome.
/// </summary>
/// <param name="Id">The venue identifier.</param>
/// <param name="Name">The venue display name.</param>
/// <param name="City">The city of the venue address, if specified.</param>
/// <param name="Country">The country of the venue address, if specified.</param>
/// <param name="Latitude">The venue latitude in decimal degrees, if specified.</param>
/// <param name="Longitude">The venue longitude in decimal degrees, if specified.</param>
/// <param name="GeocodingStatus">The outcome of resolving the venue coordinates (Pending, Resolved, NotFound, Failed).</param>
/// <param name="GeocodingErrorCode">The error code reported by the last failed geocoding attempt, if any.</param>
/// <param name="LastGeocodingAttemptOn">The date and time of the last geocoding attempt, if any.</param>
/// <param name="IsManuallyEdited">Indicates whether the venue is locked from synchronization by a manual edit.</param>
/// <param name="SyncState">The synchronization state (Synced, ManuallyLocked, LocalOnly).</param>
/// <param name="ExternalProvider">The provider identity, or null for locally created venues.</param>
/// <param name="FixturesCount">The number of non-deleted fixtures assigned to the venue.</param>
/// <param name="Audit">Audit and soft-delete metadata.</param>
public sealed record AdminVenueListItemResponse(
    Guid Id,
    string Name,
    string? City,
    string? Country,
    double? Latitude,
    double? Longitude,
    string GeocodingStatus,
    string? GeocodingErrorCode,
    DateTimeOffset? LastGeocodingAttemptOn,
    bool IsManuallyEdited,
    string SyncState,
    ExternalProviderResponse? ExternalProvider,
    int FixturesCount,
    AuditInfoResponse Audit);
