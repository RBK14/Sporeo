// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;

namespace Sporeo.BuildingBlocks.Infrastructure.Messaging.Serialization;

/// <summary>
/// The JSON settings of the messages on the event bus.
/// </summary>
public static class EventBusSerialization
{
    /// <summary>
    /// Adds the converters the messages need: domain events carry typed identifiers, written as GUID strings.
    /// </summary>
    /// <remarks>
    /// MassTransit keeps these settings for the whole process, so a test bus must apply them as well to read the
    /// messages the same way.
    /// </remarks>
    /// <param name="bus">The bus being configured.</param>
    public static void ConfigureEventBusSerialization(this IBusFactoryConfigurator bus)
    {
        ArgumentNullException.ThrowIfNull(bus);

        bus.ConfigureJsonSerializerOptions(options =>
        {
            if (!options.Converters.Any(converter => converter is TypedIdJsonConverterFactory))
                options.Converters.Add(new TypedIdJsonConverterFactory());

            return options;
        });
    }
}
