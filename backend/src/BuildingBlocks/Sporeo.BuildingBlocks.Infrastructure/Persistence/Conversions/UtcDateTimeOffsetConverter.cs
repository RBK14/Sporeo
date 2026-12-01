// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Sporeo.BuildingBlocks.Infrastructure.Persistence.Conversions;

/// <summary>
/// Converts a <see cref="DateTimeOffset"/> to UTC before it is written, and reads it back unchanged.
/// </summary>
/// <remarks>
/// Npgsql writes a <see cref="DateTimeOffset"/> to <c>timestamp with time zone</c> only with an offset of zero and
/// throws for any other; the column keeps only the instant anyway. Converting on write keeps the same instant, so a
/// value with a local offset is stored instead of failing the save. It is read back with an offset of zero, the only
/// one PostgreSQL returns. The provider type stays <see cref="DateTimeOffset"/>, so the column type and the
/// migrations do not change.
/// </remarks>
public sealed class UtcDateTimeOffsetConverter : ValueConverter<DateTimeOffset, DateTimeOffset>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UtcDateTimeOffsetConverter"/> class.
    /// </summary>
    public UtcDateTimeOffsetConverter()
        : base(value => value.ToUniversalTime(), value => value)
    {
    }
}
