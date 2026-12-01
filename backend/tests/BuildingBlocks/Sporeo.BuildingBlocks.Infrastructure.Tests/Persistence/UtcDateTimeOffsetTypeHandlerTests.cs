// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Data;
using Dapper;
using FluentAssertions;
using Npgsql;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Dapper;

namespace Sporeo.BuildingBlocks.Infrastructure.Tests.Persistence;

public sealed class UtcDateTimeOffsetTypeHandlerTests
{
    private static readonly DateTimeOffset LocalTime = new(2026, 10, 30, 14, 30, 0, TimeSpan.FromHours(2));
    private static readonly DateTime UtcTime = new(2026, 10, 30, 12, 30, 0, DateTimeKind.Utc);

    private readonly UtcDateTimeOffsetTypeHandler _handler = new();

    [Fact]
    public void SetValue_WithLocalOffset_ShouldWriteTheInstantInUtc()
    {
        var parameter = new NpgsqlParameter();

        _handler.SetValue(parameter, LocalTime);

        parameter.DbType.Should().Be(DbType.DateTimeOffset);
        var value = parameter.Value.Should().BeOfType<DateTimeOffset>().Subject;
        value.Offset.Should().Be(TimeSpan.Zero);
        value.Should().Be(LocalTime);
    }

    [Fact]
    public void Parse_WithUtcDateTime_ShouldReturnTheSameInstantWithZeroOffset()
    {
        // What Npgsql returns for timestamp with time zone.
        var value = _handler.Parse(UtcTime);

        value.Offset.Should().Be(TimeSpan.Zero);
        value.UtcDateTime.Should().Be(UtcTime);
    }

    [Fact]
    public void Parse_WithUnspecifiedDateTime_ShouldReadItAsUtc()
    {
        var value = _handler.Parse(DateTime.SpecifyKind(UtcTime, DateTimeKind.Unspecified));

        value.Should().Be(new DateTimeOffset(UtcTime));
        value.Offset.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public void Parse_WithLocalDateTime_ShouldReturnItsInstantInUtc()
    {
        var value = _handler.Parse(UtcTime.ToLocalTime());

        value.Should().Be(new DateTimeOffset(UtcTime));
        value.Offset.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public void Parse_WithDateTimeOffset_ShouldReturnItsInstantInUtc()
    {
        var value = _handler.Parse(LocalTime);

        value.Should().Be(LocalTime);
        value.Offset.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public void Parse_WithUnsupportedValue_ShouldThrow()
    {
        var act = () => _handler.Parse(42);

        act.Should().Throw<DataException>().WithMessage("*Int32*DateTimeOffset*");
    }

    [Theory]
    [InlineData(typeof(DateTimeOffset))]
    [InlineData(typeof(DateTimeOffset?))]
    public void Register_ShouldMakeDapperWriteParametersThroughTheHandler(Type type)
    {
        PostgresDapperConventions.Register();
        PostgresDapperConventions.Register();

        // The only public way to ask Dapper which handler it writes a parameter type with.
#pragma warning disable CS0618
        SqlMapper.LookupDbType(type, "value", demand: false, out var handler);
#pragma warning restore CS0618

        handler.Should().BeOfType<UtcDateTimeOffsetTypeHandler>();
    }

    [Fact]
    public void Register_ShouldMakeDapperReadDateTimesThroughTheHandler()
    {
        PostgresDapperConventions.Register();

        // Unspecified rather than UTC: Dapper's own implicit conversion would give it the local offset of the machine,
        // the handler reads it as UTC, so on any machine outside UTC the test tells the two apart.
        var unspecified = DateTime.SpecifyKind(UtcTime, DateTimeKind.Unspecified);

        using var table = new DataTable();
        table.Columns.Add(nameof(DatedRow.At), typeof(DateTime));
        table.Columns.Add(nameof(DatedRow.OptionalAt), typeof(DateTime));
        table.Columns.Add(nameof(DatedRow.MissingAt), typeof(DateTime));
        table.Rows.Add(unspecified, unspecified, DBNull.Value);

        using var reader = table.CreateDataReader();
        var row = reader.Parse<DatedRow>().Single();

        row.At.Should().Be(new DateTimeOffset(UtcTime));
        row.At.Offset.Should().Be(TimeSpan.Zero);
        row.OptionalAt.Should().Be(new DateTimeOffset(UtcTime));
        row.OptionalAt!.Value.Offset.Should().Be(TimeSpan.Zero);
        row.MissingAt.Should().BeNull();
    }

    private sealed class DatedRow
    {
        public DateTimeOffset At { get; init; }

        public DateTimeOffset? OptionalAt { get; init; }

        public DateTimeOffset? MissingAt { get; init; }
    }
}
