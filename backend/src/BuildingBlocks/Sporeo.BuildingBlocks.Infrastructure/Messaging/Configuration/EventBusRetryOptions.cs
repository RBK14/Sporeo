// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.ComponentModel.DataAnnotations;

namespace Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;

/// <summary>
/// Configurable retry budget for consumers of integration messages.
/// </summary>
/// <remarks>
/// Failures are retried on two levels. Immediate retries run in memory within seconds and cover short glitches such as
/// a dropped database connection. Once they are exhausted, the message is redelivered through the broker after an
/// exponentially growing delay, which covers longer outages of an external dependency. When redeliveries are
/// exhausted too, the message is moved to the endpoint's <c>_error</c> queue and a <c>Fault</c> is published.
/// A message is attempted at most <c>(ImmediateRetryLimit + 1) * (RedeliveryLimit + 1)</c> times.
/// </remarks>
public sealed class EventBusRetryOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "EventBus:Retry";

    /// <summary>
    /// Maximum number of in-memory retries of a single delivery.
    /// </summary>
    [Range(0, 10)]
    public int ImmediateRetryLimit { get; set; } = 3;

    /// <summary>
    /// Delay before the first in-memory retry.
    /// </summary>
    public TimeSpan ImmediateMinInterval { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Upper bound of the delay between in-memory retries.
    /// </summary>
    public TimeSpan ImmediateMaxInterval { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Base step by which the delay between in-memory retries grows exponentially.
    /// </summary>
    public TimeSpan ImmediateIntervalDelta { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>
    /// Maximum number of delayed redeliveries through the broker before the message is dead-lettered.
    /// </summary>
    [Range(0, 20)]
    public int RedeliveryLimit { get; set; } = 4;

    /// <summary>
    /// Delay before the first redelivery.
    /// </summary>
    public TimeSpan RedeliveryMinInterval { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Upper bound of the delay between redeliveries.
    /// </summary>
    public TimeSpan RedeliveryMaxInterval { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Base step by which the delay between redeliveries grows exponentially.
    /// </summary>
    public TimeSpan RedeliveryIntervalDelta { get; set; } = TimeSpan.FromMinutes(2);
}
