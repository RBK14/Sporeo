// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;
using IPNetwork = System.Net.IPNetwork;

namespace Sporeo.BuildingBlocks.Api.Proxies;

/// <summary>
/// Configures the forwarded headers middleware from the validated <see cref="TrustedProxyOptions"/>.
/// </summary>
internal sealed class ConfigureForwardedHeadersOptions(
    IOptions<TrustedProxyOptions> options) : IConfigureOptions<ForwardedHeadersOptions>
{
    /// <inheritdoc />
    public void Configure(ForwardedHeadersOptions forwarded)
    {
        var settings = options.Value;

        // The client address and the scheme only. X-Forwarded-Host stays ignored: no service builds addresses from
        // the host (the Identity issuer is explicit), and trusting it would only open the door to host header attacks.
        forwarded.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

        // The defaults trust loopback; only the proxies of the configuration are trusted.
        forwarded.KnownProxies.Clear();
        forwarded.KnownIPNetworks.Clear();

        foreach (var proxy in settings.KnownProxies)
        {
            forwarded.KnownProxies.Add(IPAddress.Parse(proxy));
        }

        foreach (var network in settings.KnownNetworks)
        {
            forwarded.KnownIPNetworks.Add(IPNetwork.Parse(network));
        }
    }
}
