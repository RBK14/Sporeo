// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Conversions;

namespace Sporeo.BuildingBlocks.Infrastructure.Tests.Persistence;

public sealed class UtcDateTimeOffsetConverterTests
{
    private static readonly DateTimeOffset LocalTime = new(2026, 10, 30, 14, 30, 0, TimeSpan.FromHours(2));

    [Fact]
    public void ConvertToProvider_WithLocalOffset_ShouldKeepTheInstantInUtc()
    {
        var stored = (DateTimeOffset)new UtcDateTimeOffsetConverter().ConvertToProvider(LocalTime)!;

        stored.Offset.Should().Be(TimeSpan.Zero);
        stored.UtcDateTime.Should().Be(LocalTime.UtcDateTime);
    }

    [Fact]
    public void ConvertFromProvider_ShouldReturnTheValueUnchanged()
    {
        var utc = LocalTime.ToUniversalTime();

        var read = (DateTimeOffset)new UtcDateTimeOffsetConverter().ConvertFromProvider(utc)!;

        read.Should().Be(utc);
        read.Offset.Should().Be(TimeSpan.Zero);
    }

    [Theory]
    [InlineData(nameof(DatedEntity.At))]
    [InlineData(nameof(DatedEntity.OptionalAt))]
    public void UseUtcDateTimeOffsets_ShouldConvertEveryDateTimeOffsetProperty(string propertyName)
    {
        using var dbContext = new DatedDbContext();

        var property = dbContext.Model.FindEntityType(typeof(DatedEntity))!.FindProperty(propertyName)!;

        property.GetValueConverter().Should().BeOfType<UtcDateTimeOffsetConverter>();
        property.GetColumnType().Should().Be("timestamp with time zone", "the provider type, and so the column, stay the same");
    }

    private sealed class DatedEntity
    {
        public Guid Id { get; set; }

        public DateTimeOffset At { get; set; }

        public DateTimeOffset? OptionalAt { get; set; }
    }

    // The model is only built, never connected, so the connection string is a placeholder.
    private sealed class DatedDbContext : DbContext
    {
        public DbSet<DatedEntity> Entities => Set<DatedEntity>();

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
            optionsBuilder.UseNpgsql("Host=localhost;Database=dates;Username=postgres;Password=postgres");

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
            configurationBuilder.UseUtcDateTimeOffsets();
    }
}
