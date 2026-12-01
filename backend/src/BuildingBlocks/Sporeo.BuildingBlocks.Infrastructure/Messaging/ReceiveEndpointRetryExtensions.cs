// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
using Sporeo.BuildingBlocks.Infrastructure.Messaging.Configuration;

namespace Sporeo.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// Applies the shared retry policy to receive endpoints.
/// </summary>
public static class ReceiveEndpointRetryExtensions
{
    /// <summary>
    /// Configures exponential in-memory retries wrapped by exponential delayed redeliveries.
    /// Must be applied before an Entity Framework outbox, so every attempt runs in a transaction of its own.
    /// </summary>
    /// <param name="endpoint">The receive endpoint to configure.</param>
    /// <param name="options">The retry budget.</param>
    /// <param name="configureImmediateRetry">
    /// Optional exception filters for in-memory retries only, for failures that a retry within seconds cannot fix,
    /// such as a rate limit; they still reach the delayed redeliveries.
    /// </param>
    public static void UseEventBusRetryPolicy(
        this IReceiveEndpointConfigurator endpoint,
        EventBusRetryOptions options,
        Action<IRetryConfigurator>? configureImmediateRetry = null)
    {
        ArgumentNullException.ThrowIfNull(endpoint);
        ArgumentNullException.ThrowIfNull(options);

        // A zero limit skips the level: MassTransit's exponential policy fails on an empty list of intervals.
        // Redelivery must be registered first, so it wraps the in-memory retries and only runs once they are exhausted.
        if (options.RedeliveryLimit > 0)
        {
            endpoint.UseDelayedRedelivery(retry => retry.Exponential(
                options.RedeliveryLimit,
                options.RedeliveryMinInterval,
                options.RedeliveryMaxInterval,
                options.RedeliveryIntervalDelta));
        }

        if (options.ImmediateRetryLimit > 0)
        {
            endpoint.UseMessageRetry(retry =>
            {
                retry.Exponential(
                    options.ImmediateRetryLimit,
                    options.ImmediateMinInterval,
                    options.ImmediateMaxInterval,
                    options.ImmediateIntervalDelta);

                configureImmediateRetry?.Invoke(retry);
            });
        }
    }
}
