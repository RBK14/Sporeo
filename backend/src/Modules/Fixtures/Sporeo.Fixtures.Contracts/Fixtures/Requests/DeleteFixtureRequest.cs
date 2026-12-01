// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Fixtures.Requests;

/// <summary>
/// Route parameters for soft-deleting a single fixture.
/// </summary>
/// <param name="FixtureId">The identifier of the fixture to delete.</param>
public sealed record DeleteFixtureRequest(Guid FixtureId);
