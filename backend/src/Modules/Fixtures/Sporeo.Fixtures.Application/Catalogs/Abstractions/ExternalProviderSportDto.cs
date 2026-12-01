// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Application.Catalogs.Abstractions;

/// <summary>
/// Provider-agnostic sport payload used by the admin catalog.
/// </summary>
/// <param name="ProviderId">The sport identifier assigned by the external provider.</param>
/// <param name="ProviderKey">The key of the external provider.</param>
/// <param name="Name">The display name of the sport.</param>
public sealed record ExternalProviderSportDto(
    string ProviderId,
    ExternalProviderKey ProviderKey,
    string Name);
