// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.ComponentModel.DataAnnotations;

namespace Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;

/// <summary>
/// Configuration of the Entity Framework inbox and outbox shared by the services.
/// </summary>
/// <remarks>
/// The inbox drops a message only when one with the same identifier was already consumed, and only while it keeps the
/// state of that consumption. Duplicates come from the sender sending the message again, for example its outbox
/// retrying after a lost confirmation, and from the broker redelivering a message whose acknowledgement was lost.
/// The window must therefore outlast the retries of the sending service, which cannot be checked here.
/// While the bus is registered, <see cref="EventBusOutboxOptionsValidator"/> only compares it with the retry budget of
/// this service in the configuration, as a heuristic: the services share the same retry defaults, so a window shorter
/// than this budget is almost certainly too short for the senders as well.
/// </remarks>
public sealed class EventBusOutboxOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "EventBus:Outbox";

    /// <summary>
    /// How long the inbox keeps the state of a consumed message to recognize it as a duplicate.
    /// </summary>
    [Range(
        typeof(TimeSpan),
        "00:01:00",
        "30.00:00:00",
        ParseLimitsInInvariantCulture = true,
        ConvertValueInInvariantCulture = true)]
    public TimeSpan DuplicateDetectionWindow { get; set; } = TimeSpan.FromDays(1);
}
