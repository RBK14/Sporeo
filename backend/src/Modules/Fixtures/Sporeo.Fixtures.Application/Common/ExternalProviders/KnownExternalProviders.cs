// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Fixtures.Domain.Common.ExternalProviders;

namespace Sporeo.Fixtures.Application.Common.ExternalProviders;

/// <summary>
/// The external data providers supported by the module. The single source of provider keys and display names:
/// supporting another provider means adding its definition here and registering its client.
/// </summary>
public static class KnownExternalProviders
{
    /// <summary>
    /// TheSportsDB (https://www.thesportsdb.com).
    /// </summary>
    public static readonly ExternalProviderDefinition TheSportsDb =
        new(ExternalProviderKey.FromValue("thesportsdb"), "TheSportsDB");

    /// <summary>
    /// Gets every supported provider.
    /// </summary>
    public static IReadOnlyList<ExternalProviderDefinition> All { get; } = [TheSportsDb];

    /// <summary>
    /// Finds a supported provider by its key.
    /// </summary>
    /// <param name="key">The provider key.</param>
    /// <returns>The provider definition, or <see langword="null"/> when the key is not supported.</returns>
    public static ExternalProviderDefinition? Find(string? key) =>
        key is null ? null : All.FirstOrDefault(provider => provider.Key.Value == key);

    /// <summary>
    /// Determines whether the key belongs to a supported provider. Keys are matched exactly (ordinal).
    /// </summary>
    /// <param name="key">The provider key.</param>
    /// <returns><see langword="true"/> when the provider is supported.</returns>
    public static bool IsKnown(string? key) => Find(key) is not null;

    /// <summary>
    /// Gets the display name of a provider, falling back to the key for a provider that is no longer supported.
    /// </summary>
    /// <param name="key">The provider key.</param>
    /// <returns>The display name.</returns>
    public static string GetDisplayName(string key) => Find(key)?.DisplayName ?? key;
}
