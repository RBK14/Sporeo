// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Application.Abstractions.Execution;
using Sporeo.Fixtures.Domain.Fixtures.ValueObjects;

namespace Sporeo.Fixtures.Application.Fixtures.Queries.GetAdminFixtureDetails;

/// <summary>
/// Query that retrieves the full administrative view of a fixture, including soft-deleted fixtures.
/// </summary>
/// <param name="FixtureId">The identifier of the fixture to retrieve.</param>
public sealed record GetAdminFixtureDetailsQuery(FixtureId FixtureId) : IQuery<AdminFixtureDetailsReadModel>;
