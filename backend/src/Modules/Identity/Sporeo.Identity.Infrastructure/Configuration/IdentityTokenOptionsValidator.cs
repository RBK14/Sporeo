// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.Options;

namespace Sporeo.Identity.Infrastructure.Configuration;

/// <summary>
/// Rejects a relative issuer and lifetimes that would issue unusable tokens.
/// </summary>
internal sealed class IdentityTokenOptionsValidator : IValidateOptions<IdentityTokenOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, IdentityTokenOptions options)
    {
        var failures = new List<string>();
        const string section = IdentityTokenOptions.SectionName;

        if (options.Issuer is { IsAbsoluteUri: false })
        {
            failures.Add($"{section}:Issuer must be an absolute URI.");
        }

        if (options.AccessTokenLifetime <= TimeSpan.Zero)
        {
            failures.Add($"{section}:AccessTokenLifetime must be positive.");
        }

        if (options.RefreshTokenLifetime <= TimeSpan.Zero)
        {
            failures.Add($"{section}:RefreshTokenLifetime must be positive.");
        }

        if (options.AdminRefreshTokenLifetime <= TimeSpan.Zero ||
            options.AdminRefreshTokenLifetime > options.RefreshTokenLifetime)
        {
            failures.Add($"{section}:AdminRefreshTokenLifetime must be positive and not longer than RefreshTokenLifetime.");
        }

        if (options.RefreshTokenReuseLeeway < TimeSpan.Zero)
        {
            failures.Add($"{section}:RefreshTokenReuseLeeway must not be negative.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
