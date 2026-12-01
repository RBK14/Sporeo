// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.ComponentModel.DataAnnotations;

namespace Sporeo.Gateway.Limits;

/// <summary>
/// The limits of every request that enters the gateway, bound from the <c>Limits</c> section.
/// </summary>
public sealed class RequestLimitsOptions
{
    /// <summary>
    /// The configuration section the options are bound from.
    /// </summary>
    public const string SectionName = "Limits";

    /// <summary>
    /// Gets the time a request may take, the service's response included. A route sets a longer one with its own
    /// <c>Timeout</c> in the <c>ReverseProxy</c> section. At most 100 seconds: past them YARP gives up on a silent
    /// service anyway (the <c>ActivityTimeout</c> of a cluster), so a longer value would never apply.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:00.001", "00:01:40")]
    public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Gets the largest request body in bytes.
    /// </summary>
    [Range(1, long.MaxValue)]
    public long MaxRequestBodySize { get; init; } = 1024 * 1024;
}
