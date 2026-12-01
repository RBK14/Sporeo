// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using Microsoft.Extensions.Options;

namespace Sporeo.BuildingBlocks.Api.Proxies;

/// <summary>
/// Rejects proxy addresses and networks that do not parse, so a typo stops the host instead of trusting nobody.
/// </summary>
internal sealed class TrustedProxyOptionsValidator : IValidateOptions<TrustedProxyOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, TrustedProxyOptions options)
    {
        var failures = new List<string>();
        const string section = TrustedProxyOptions.SectionName;

        foreach (var proxy in options.KnownProxies)
        {
            if (!IPAddress.TryParse(proxy, out _))
            {
                failures.Add($"{section}:KnownProxies contains '{proxy}', which is not an IP address.");
            }
        }

        foreach (var network in options.KnownNetworks)
        {
            if (!IPNetwork.TryParse(network, out _))
            {
                failures.Add(
                    $"{section}:KnownNetworks contains '{network}', which is not a network in CIDR notation (e.g. 10.0.0.0/24).");
            }
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
