// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Sporeo.Identity.Infrastructure.Configuration;

/// <summary>
/// Rejects an enabled seed outside Development and an enabled seed without the administrator credentials.
/// </summary>
internal sealed class IdentitySeedOptionsValidator(IHostEnvironment environment) : IValidateOptions<IdentitySeedOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, IdentitySeedOptions options)
    {
        if (!options.Enabled)
        {
            return ValidateOptionsResult.Success;
        }

        var failures = new List<string>();

        if (!environment.IsDevelopment())
        {
            failures.Add(
                $"{IdentitySeedOptions.SectionName}:Enabled is allowed only in Development; " +
                "create the first administrator with the service CLI.");
        }

        if (string.IsNullOrWhiteSpace(options.AdminEmail))
        {
            failures.Add($"{IdentitySeedOptions.SectionName}:AdminEmail is required when the seed is enabled.");
        }

        if (string.IsNullOrWhiteSpace(options.AdminPassword))
        {
            failures.Add($"{IdentitySeedOptions.SectionName}:AdminPassword is required when the seed is enabled.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
