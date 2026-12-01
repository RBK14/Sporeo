// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Queries.GetNearbyFixtures;

/// <summary>
/// Summary item returned when listing fixtures near a geographic point.
/// </summary>
/// <param name="Id">The fixture identifier.</param>
/// <param name="Name">The fixture display name.</param>
/// <param name="StartDate">The scheduled start date and time.</param>
/// <param name="SportName">The display name of the fixture sport.</param>
/// <param name="LeagueName">The display name of the fixture league, if assigned.</param>
/// <param name="DistanceInMeters">The distance in meters from the search origin to the fixture venue.</param>
/// <param name="Latitude">The venue latitude in decimal degrees.</param>
/// <param name="Longitude">The venue longitude in decimal degrees.</param>
/// <param name="VenueName">The display name of the fixture venue.</param>
/// <param name="VenueCity">The city of the fixture venue, if known.</param>
public sealed record NearbyFixtureListItemReadModel(
    FixtureId Id,
    string Name,
    DateTimeOffset StartDate,
    string SportName,
    string? LeagueName,
    double DistanceInMeters,
    double Latitude,
    double Longitude,
    string VenueName,
    string? VenueCity);
