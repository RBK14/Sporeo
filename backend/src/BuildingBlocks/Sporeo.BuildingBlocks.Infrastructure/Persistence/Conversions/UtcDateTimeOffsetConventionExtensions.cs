// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.EntityFrameworkCore;

namespace Sporeo.BuildingBlocks.Infrastructure.Persistence.Conversions;

/// <summary>
/// Applies <see cref="UtcDateTimeOffsetConverter"/> to every date of a model, from <c>ConfigureConventions</c>.
/// </summary>
public static class UtcDateTimeOffsetConventionExtensions
{
    /// <summary>
    /// Stores every <see cref="DateTimeOffset"/> and <see cref="Nullable{DateTimeOffset}"/> property of the model in
    /// UTC with <see cref="UtcDateTimeOffsetConverter"/>.
    /// </summary>
    /// <remarks>
    /// A convention rather than a converter per property, so a date added later cannot be forgotten. The configuration
    /// of the non-nullable type also covers the nullable one, and EF Core never passes <see langword="null"/> to the
    /// converter.
    /// </remarks>
    /// <param name="configurationBuilder">The model configuration builder of the context.</param>
    /// <returns>The same <paramref name="configurationBuilder"/> instance for chaining.</returns>
    public static ModelConfigurationBuilder UseUtcDateTimeOffsets(this ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);

        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcDateTimeOffsetConverter>();

        return configurationBuilder;
    }
}
