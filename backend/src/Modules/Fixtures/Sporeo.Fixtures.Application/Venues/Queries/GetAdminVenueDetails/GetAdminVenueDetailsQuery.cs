// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Venues.ValueObjects;

namespace Sporeo.Fixtures.Application.Venues.Queries.GetAdminVenueDetails;

/// <summary>
/// Query that retrieves the full administrative view of a venue, including soft-deleted venues.
/// </summary>
/// <param name="VenueId">The identifier of the venue to retrieve.</param>
public sealed record GetAdminVenueDetailsQuery(VenueId VenueId) : IQuery<AdminVenueDetailsReadModel>;
