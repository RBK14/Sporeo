// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Contracts.Sports.Requests;

/// <summary>
/// Request body for creating a sport.
/// </summary>
/// <param name="Name">The sport display name.</param>
public sealed record CreateSportRequest(string Name);
