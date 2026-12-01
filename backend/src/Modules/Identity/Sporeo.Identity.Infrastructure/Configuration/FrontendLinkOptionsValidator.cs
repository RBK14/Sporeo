// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Sporeo.Identity.Infrastructure.Configuration;

/// <summary>
/// Rejects a frontend address that the e-mail links cannot be built on: a relative one, which configuration binds
/// without complaint, one that is not HTTP, plain HTTP outside Development and one with a query or fragment.
/// </summary>
internal sealed class FrontendLinkOptionsValidator(IHostEnvironment environment) : IValidateOptions<FrontendLinkOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, FrontendLinkOptions options)
    {
        if (options.BaseUrl is null)
        {
            // Reported by [Required].
            return ValidateOptionsResult.Success;
        }

        const string key = $"{FrontendLinkOptions.SectionName}:BaseUrl";

        if (!options.BaseUrl.IsAbsoluteUri)
        {
            return ValidateOptionsResult.Fail($"{key} must be an absolute URI, e.g. https://app.sporeo.app.");
        }

        var failures = new List<string>();
        var baseUrl = options.BaseUrl;

        if (baseUrl.Scheme != Uri.UriSchemeHttps && baseUrl.Scheme != Uri.UriSchemeHttp)
        {
            failures.Add($"{key} must use http or https.");
        }
        else if (baseUrl.Scheme == Uri.UriSchemeHttp && !environment.IsDevelopment())
        {
            failures.Add($"{key} must use https outside Development; the links carry password reset tokens.");
        }

        if (baseUrl.Query.Length > 0 || baseUrl.Fragment.Length > 0)
        {
            failures.Add($"{key} must not have a query or a fragment; the links add their own parameters.");
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
