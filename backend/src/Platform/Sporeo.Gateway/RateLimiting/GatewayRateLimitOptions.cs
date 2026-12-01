// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.BuildingBlocks.Api.RateLimiting;

namespace Sporeo.Gateway.RateLimiting;

/// <summary>
/// The limits of all the traffic of one client, bound from the <c>RateLimiting</c> section. They must stay well above
/// the limits of the services (e.g. Identity:RateLimiting:Refresh, 300 a minute), so the gateway never stops a client
/// before a service would.
/// </summary>
public sealed class GatewayRateLimitOptions
{
    /// <summary>
    /// The configuration section the options are bound from.
    /// </summary>
    public const string SectionName = "RateLimiting";

    /// <summary>
    /// Gets the limit of the requests without a valid access token, per client address. Behind carrier-grade NAT many
    /// users share one address, so it is the higher one.
    /// </summary>
    public SlidingWindowLimit Anonymous { get; init; } =
        new() { PermitLimit = 1200, Window = TimeSpan.FromMinutes(1), SegmentsPerWindow = 6 };

    /// <summary>
    /// Gets the limit of the requests with a valid access token, per user (the <c>sub</c> of the token).
    /// </summary>
    public SlidingWindowLimit Authenticated { get; init; } =
        new() { PermitLimit = 600, Window = TimeSpan.FromMinutes(1), SegmentsPerWindow = 6 };
}
