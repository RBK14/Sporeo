// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Writing;

/// <summary>
/// Design-time factory for EF Core tools (<c>dotnet ef migrations</c>).
/// Prefer <c>ConnectionStrings__fixtures-db</c> when set; otherwise uses a local placeholder
/// that is never used for a live connection during <c>migrations add</c> / <c>script</c>.
/// </summary>
public sealed class FixturesDbContextFactory()
    : PostgresDesignTimeDbContextFactory<FixturesDbContext>("fixtures-db", "fixtures")
{
    /// <inheritdoc />
    protected override void ConfigureNpgsql(NpgsqlDbContextOptionsBuilder npgsql) => npgsql.UseNetTopologySuite();

    /// <inheritdoc />
    protected override FixturesDbContext Create(DbContextOptions<FixturesDbContext> options) => new(options);
}
