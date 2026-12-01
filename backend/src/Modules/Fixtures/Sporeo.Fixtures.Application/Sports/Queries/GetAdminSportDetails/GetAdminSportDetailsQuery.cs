// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Sports.ValueObjects;

namespace Sporeo.Fixtures.Application.Sports.Queries.GetAdminSportDetails;

/// <summary>
/// Query that retrieves the full administrative view of a sport, including soft-deleted sports.
/// </summary>
/// <param name="SportId">The identifier of the sport to retrieve.</param>
public sealed record GetAdminSportDetailsQuery(SportId SportId) : IQuery<AdminSportDetailsReadModel>;
