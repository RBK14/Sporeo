using System.Text;

namespace Sporeo.Location.Infrastructure.Providers;

/// <summary>
/// Builds the single-line venue address sent to every geocoding provider and used as the cache key,
/// so a result found by one provider is reused for the same venue regardless of which provider found it.
/// </summary>
internal static class GeocodingAddressNormalizer
{
    private static readonly string[] WordsToRemove =
    [
        "The",
    ];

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

        foreach (var word in WordsToRemove)
        {
            var prefix = word + " ";
            if (sanitized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                sanitized = sanitized.Substring(prefix.Length).TrimStart();
            }

            var suffix = " " + word;
            if (sanitized.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                sanitized = sanitized.Substring(0, sanitized.Length - suffix.Length).TrimEnd();
            }
        }

        return sanitized;
    }

    private static string CollapseWhitespace(string value)
    {
        var builder = new StringBuilder(value.Length);
        var previousWasWhitespace = false;

        foreach (var character in value.Trim())
        {
            if (char.IsWhiteSpace(character))
            {
                if (previousWasWhitespace)
                    continue;

                builder.Append(' ');
                previousWasWhitespace = true;
                continue;
            }

            builder.Append(character);
            previousWasWhitespace = false;
        }

        return builder.ToString();
    }
}
