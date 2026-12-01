// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Fixtures.Requests;

/// <summary>
/// Body for manually correcting a fixture. Replaces the name, start date and venue as a whole
/// and locks the fixture from external synchronization.
/// </summary>
/// <param name="Name">The display name of the fixture.</param>
/// <param name="StartDate">The scheduled start date and time; required.</param>
/// <param name="VenueId">The venue where the fixture takes place, or <see langword="null"/> to remove the venue.</param>
public sealed record UpdateFixtureMetadataRequest(
    string Name,
    DateTimeOffset? StartDate,
    Guid? VenueId);
