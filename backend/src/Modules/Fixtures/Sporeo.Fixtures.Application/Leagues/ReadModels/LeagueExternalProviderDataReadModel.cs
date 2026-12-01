// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Application.Leagues.ReadModels;

/// <summary>
/// External provider identity of a league, read by the outbound provider gateway.
/// </summary>
/// <param name="ProviderKey">The key of the external provider, or <see langword="null"/> for a manually created league.</param>
/// <param name="ProviderId">The league identifier assigned by the external provider, or <see langword="null"/> for a manually created league.</param>
public sealed record LeagueExternalProviderDataReadModel(
    string? ProviderKey,
    string? ProviderId);
