// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.BuildingBlocks.Api.Proxies;

/// <summary>
/// The reverse proxies whose <c>X-Forwarded-For</c> and <c>X-Forwarded-Proto</c> headers a host trusts, bound from the
/// <c>ForwardedHeaders</c> section. Nothing is trusted by default, not even loopback, so a client cannot fake its address
/// or scheme; each environment lists its own proxies, e.g. the gateway in front of a service or the TLS terminator
/// in front of the gateway.
/// </summary>
public sealed class TrustedProxyOptions
{
    /// <summary>
    /// The configuration section the options are bound from.
    /// </summary>
    public const string SectionName = "ForwardedHeaders";

    /// <summary>
    /// Gets the addresses of single trusted proxies, e.g. <c>10.0.0.4</c> or <c>::1</c>.
    /// </summary>
    public string[] KnownProxies { get; init; } = [];

    /// <summary>
    /// Gets the trusted networks in CIDR notation, e.g. <c>10.0.0.0/24</c> or <c>127.0.0.0/8</c>.
    /// </summary>
    public string[] KnownNetworks { get; init; } = [];
}
