// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Domain.Events;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Domain.Venues.Events;

/// <summary>
/// Raised when a venue without coordinates needs geocoding: either when it is created without coordinates,
/// or when an administrator requests another geocoding attempt.
/// </summary>
/// <param name="VenueId">The identifier of the venue to geocode.</param>
/// <param name="IgnoreCachedMiss">
/// <see langword="true"/> when the geocoding must reach the provider even if an earlier lookup of the same address
/// was cached as not found (an administrator's retry); <see langword="false"/> for the first geocoding of a new venue.
/// </param>
public sealed record VenueGeocodingRequestedDomainEvent(VenueId VenueId, bool IgnoreCachedMiss) : DomainEvent;
