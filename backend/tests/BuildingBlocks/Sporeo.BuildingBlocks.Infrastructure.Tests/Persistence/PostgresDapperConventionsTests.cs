// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Data;
using Dapper;
using FluentAssertions;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Dapper;

namespace Sporeo.BuildingBlocks.Infrastructure.Tests.Persistence;

public sealed class PostgresDapperConventionsTests
{
    [Fact]
    public void Register_ShouldReadSnakeCaseColumnsIntoPascalCaseMembers()
    {
        PostgresDapperConventions.Register();
        PostgresDapperConventions.Register();

        var createdAt = new DateTime(2026, 10, 30, 12, 30, 0, DateTimeKind.Utc);
        using var table = new DataTable();
        table.Columns.Add("display_name", typeof(string));
        table.Columns.Add("created_at", typeof(DateTime));
        table.Rows.Add("Player", createdAt);

        using var reader = table.CreateDataReader();
        var row = reader.Parse<ProfileRow>().Single();

        row.DisplayName.Should().Be("Player");
        row.CreatedAt.Should().Be(new DateTimeOffset(createdAt));
        row.CreatedAt.Offset.Should().Be(TimeSpan.Zero);
    }

    private sealed class ProfileRow
    {
        public string DisplayName { get; init; } = string.Empty;

        public DateTimeOffset CreatedAt { get; init; }
    }
}
