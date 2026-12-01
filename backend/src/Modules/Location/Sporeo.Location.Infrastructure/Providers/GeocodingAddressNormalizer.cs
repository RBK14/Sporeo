// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Location.Infrastructure.Providers;

/// <summary>
/// Builds the single-line venue address sent to every geocoding provider and used as the cache key,
/// so a result found by one provider is reused for the same venue regardless of which provider found it.
/// </summary>
internal static class GeocodingAddressNormalizer
{
    /// <summary>
    /// Returns the lower-cased, whitespace-collapsed address of the venue, with its parts joined by commas.
    /// </summary>
    public static string Normalize(
        string venueName,
        string? street,
        string? city,
        string? country)
    {
        var parts = new[] { SanitizeVenueName(venueName), street, city, country }
            .Where(part => !string.IsNullOrWhiteSpace(part))
            .Select(part => CollapseWhitespace(part!).ToLowerInvariant());

        return string.Join(", ", parts);
    }

    private static string SanitizeVenueName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return name;

        var sanitized = name.Trim();

        if (sanitized.StartsWith("The ", StringComparison.OrdinalIgnoreCase))
            sanitized = sanitized[4..].TrimStart();

        if (sanitized.EndsWith(" The", StringComparison.OrdinalIgnoreCase))
            sanitized = sanitized[..^4].TrimEnd();

        return sanitized;
    }

    private static string CollapseWhitespace(string value) =>
        string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
