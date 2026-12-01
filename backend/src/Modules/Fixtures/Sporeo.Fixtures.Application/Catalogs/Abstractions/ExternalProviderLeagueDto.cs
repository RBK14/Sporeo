// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Application.Catalogs.Abstractions;

/// <summary>
/// Provider-agnostic league payload used by the admin catalog.
/// </summary>
/// <param name="ProviderId">The league identifier assigned by the external provider.</param>
/// <param name="ProviderKey">The key of the external provider.</param>
/// <param name="ProviderSportName">The sport display name used by the provider to associate the league.</param>
/// <param name="Name">The display name of the league.</param>
/// <param name="Country">The country in which the league operates, if known.</param>
public sealed record ExternalProviderLeagueDto(
    string ProviderId,
    ExternalProviderKey ProviderKey,
    string ProviderSportName,
    string Name,
    string? Country);
