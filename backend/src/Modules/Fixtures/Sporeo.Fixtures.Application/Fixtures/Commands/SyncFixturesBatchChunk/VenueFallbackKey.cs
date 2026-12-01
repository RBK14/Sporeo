// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatchChunk;

/// <summary>
/// Builds the synthetic provider identifier used for a venue the provider sent without an id.
/// </summary>
/// <remarks>
/// The format is persisted: existing venue rows were stored with it, so it must not change. Venues without an id
/// are matched by name through this key rather than by any provider-issued identifier.
/// </remarks>
internal static class VenueFallbackKey
{
    /// <summary>
    /// The prefix that marks a synthetic venue identifier.
    /// </summary>
    public const string Prefix = "fallback-";

    /// <summary>
    /// Creates the synthetic identifier for a venue name: the trimmed name with spaces replaced by hyphens and
    /// lowercased with the invariant culture, prefixed with <see cref="Prefix"/>.
    /// </summary>
    /// <param name="venueName">The venue display name as sent by the provider.</param>
    /// <returns>The synthetic venue identifier.</returns>
    public static string From(string venueName) =>
        Prefix + venueName.Trim().Replace(" ", "-").ToLowerInvariant();

    /// <summary>
    /// Determines whether a venue identifier is synthetic, meaning it was derived from a name rather than issued by the provider.
    /// </summary>
    /// <param name="providerId">The venue identifier to check.</param>
    /// <returns>True when the identifier starts with <see cref="Prefix"/>; otherwise false.</returns>
    public static bool IsFallback(string providerId) =>
        providerId.StartsWith(Prefix, StringComparison.Ordinal);
}
