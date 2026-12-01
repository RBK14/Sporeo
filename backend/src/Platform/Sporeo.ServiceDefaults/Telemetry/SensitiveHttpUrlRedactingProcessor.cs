// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.Text.RegularExpressions;
using OpenTelemetry;

namespace Sporeo.ServiceDefaults.Telemetry;

/// <summary>
/// Redacts sensitive HTTP URL fragments from OpenTelemetry activities before export.
/// </summary>
internal sealed partial class SensitiveHttpUrlRedactingProcessor : BaseProcessor<Activity>
{
    /// <inheritdoc />
    public override void OnEnd(Activity activity)
    {
        RedactTag(activity, "url.full");
        RedactTag(activity, "http.url");
        RedactTag(activity, "url.query");
        RedactTag(activity, "http.target");
        RedactTag(activity, "url.path");
    }

    private static void RedactTag(Activity activity, string tagName)
    {
        var value = activity.GetTagItem(tagName)?.ToString();
        if (string.IsNullOrWhiteSpace(value))
            return;

        var redacted = SensitiveUrlRedactor.Redact(value);
        if (!string.Equals(value, redacted, StringComparison.Ordinal))
            activity.SetTag(tagName, redacted);
    }
}

/// <summary>
/// Shared URL redaction helpers for HTTP telemetry and diagnostics.
/// </summary>
public static partial class SensitiveUrlRedactor
{
    private const string Redacted = "REDACTED";

    /// <summary>
    /// Replaces sensitive URL parts with <c>REDACTED</c>:
    /// <list type="bullet">
    /// <item>API keys sent as a path segment (TheSportsDB <c>/api/v1/json/{key}/</c>);</item>
    /// <item>sensitive query parameters: <c>key</c> (any API key sent in the query, kept as a safety net),
    /// <c>q</c> (Nominatim address), <c>srsearch</c> (Wikidata search for the venue name and city),
    /// <c>input</c> (location search text typed by a user) and <c>sessionToken</c> (location search session).</item>
    /// </list>
    /// </summary>
    /// <param name="value">The raw URL or path fragment.</param>
    /// <returns>A redacted value safe for logs and telemetry.</returns>
    public static string Redact(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value;

        var redacted = ApiKeyPathSegmentRegex().Replace(value, $"$1{Redacted}$3");
        redacted = SensitiveQueryParameterRegex().Replace(redacted, $"$1$2={Redacted}");
        return redacted;
    }

    [GeneratedRegex(@"(https?://[^/\s]+/api/v1/json/)([^/\s]+)(/)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ApiKeyPathSegmentRegex();

    // Add a parameter name to the alternation to redact it as well.
    [GeneratedRegex(@"([?&])(key|q|srsearch|input|sessionToken)=[^&]*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SensitiveQueryParameterRegex();
}
