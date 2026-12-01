// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.Options;

namespace Sporeo.Gateway.Cors;

/// <summary>
/// Rejects entries that are not an origin, so a typo such as a trailing slash stops the host instead of blocking
/// the web app in the browser.
/// </summary>
internal sealed class GatewayCorsOptionsValidator : IValidateOptions<GatewayCorsOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, GatewayCorsOptions options)
    {
        var failures = new List<string>();

        foreach (var origin in options.AllowedOrigins)
        {
            if (!IsOrigin(origin))
            {
                failures.Add(
                    $"{GatewayCorsOptions.SectionName}:AllowedOrigins contains '{origin}', which is not an origin. " +
                    "Use the scheme, host and port only, without a path or a trailing slash (e.g. https://sporeo.app).");
            }
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }

    private static bool IsOrigin(string origin) =>
        Uri.TryCreate(origin, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
        && string.Equals(uri.GetLeftPart(UriPartial.Authority), origin, StringComparison.OrdinalIgnoreCase);
}
