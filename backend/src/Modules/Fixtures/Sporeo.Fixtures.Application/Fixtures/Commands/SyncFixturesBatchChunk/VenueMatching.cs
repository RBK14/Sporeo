// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Text.RegularExpressions;

namespace Sporeo.Fixtures.Application.Fixtures.Commands.SyncFixturesBatchChunk;

/// <summary>
/// Comparison rules used to recognise the same venue when the provider did not send its identifier.
/// </summary>
internal static partial class VenueMatching
{
    /// <summary>
    /// Comparer for names already passed through <see cref="NormalizeName"/>.
    /// </summary>
    public static StringComparer NameComparer { get; } = StringComparer.OrdinalIgnoreCase;

    /// <summary>
    /// Normalizes a venue name for comparison: trims it and collapses inner whitespace to single spaces.
    /// </summary>
    /// <param name="name">The venue name.</param>
    /// <returns>The normalized name; compare it with <see cref="NameComparer"/>.</returns>
    public static string NormalizeName(string name) =>
        InnerWhitespace().Replace(name.Trim(), " ");

    /// <summary>
    /// Determines whether two names denote the same venue under the normalization rules.
    /// </summary>
    /// <param name="left">The first name.</param>
    /// <param name="right">The second name.</param>
    /// <returns>True when the normalized names are equal ignoring case.</returns>
    public static bool NamesMatch(string left, string right) =>
        NameComparer.Equals(NormalizeName(left), NormalizeName(right));

    /// <summary>
    /// Determines whether two countries do not contradict each other.
    /// </summary>
    /// <remarks>
    /// A missing country is compatible with anything: the provider often omits it, and refusing a match on that
    /// alone would bring the duplicates back.
    /// </remarks>
    /// <param name="left">The first country, if known.</param>
    /// <param name="right">The second country, if known.</param>
    /// <returns>True when either country is missing or both are equal ignoring case and surrounding whitespace.</returns>
    public static bool CountriesCompatible(string? left, string? right) =>
        string.IsNullOrWhiteSpace(left) ||
        string.IsNullOrWhiteSpace(right) ||
        string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@"\s+")]
    private static partial Regex InnerWhitespace();
}
