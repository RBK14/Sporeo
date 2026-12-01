// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Application.Catalogs.Common;

/// <summary>
/// Redis cache keys for the Fixtures service sports and leagues catalog, scoped per external provider.
/// </summary>
internal static class CatalogCacheKeys
{
    /// <summary>
    /// Builds the cache key for the sports catalog of the specified provider.
    /// </summary>
    public static string SportsKey(ExternalProviderKey providerKey) =>
        $"fixtures:catalog:{providerKey.Value}:sports";

    /// <summary>
    /// Builds the cache key for the leagues catalog of the specified provider.
    /// </summary>
    public static string LeaguesKey(ExternalProviderKey providerKey) =>
        $"fixtures:catalog:{providerKey.Value}:leagues";

    /// <summary>
    /// Builds the cache key for the time the provider was last called to refresh its catalog, successfully or not.
    /// </summary>
    public static string AttemptedAtKey(ExternalProviderKey providerKey) =>
        $"fixtures:catalog:{providerKey.Value}:attempted-at";
}
