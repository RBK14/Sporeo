// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.Options;

namespace Sporeo.BuildingBlocks.Api.Authentication;

/// <summary>
/// Rejects an authority JwtBearer cannot read the discovery document from and a negative clock skew.
/// </summary>
internal sealed class JwtAuthenticationOptionsValidator : IValidateOptions<JwtAuthenticationOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, JwtAuthenticationOptions options)
    {
        var failures = new List<string>();
        const string section = JwtAuthenticationOptions.SectionName;

        if (options.Authority is { } authority)
        {
            if (!authority.IsAbsoluteUri ||
                (authority.Scheme != Uri.UriSchemeHttps && authority.Scheme != Uri.UriSchemeHttp))
            {
                failures.Add($"{section}:Authority must be an absolute HTTP(S) URI.");
            }
            else if (options.RequireHttpsMetadata && authority.Scheme != Uri.UriSchemeHttps)
            {
                failures.Add($"{section}:Authority must use HTTPS while RequireHttpsMetadata is enabled.");
            }
        }

        if (options.ClockSkew < TimeSpan.Zero)
        {
            failures.Add($"{section}:ClockSkew must not be negative.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
