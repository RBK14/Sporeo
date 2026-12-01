// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.EntityFrameworkCore;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;

namespace Sporeo.Location.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for EF Core tools (<c>dotnet ef migrations</c>).
/// Prefer <c>ConnectionStrings__location-db</c> when set; otherwise uses a local placeholder
/// that is never used for a live connection during <c>migrations add</c> / <c>script</c>.
/// </summary>
public sealed class LocationDbContextFactory()
    : PostgresDesignTimeDbContextFactory<LocationDbContext>("location-db", "location")
{
    /// <inheritdoc />
    protected override LocationDbContext Create(DbContextOptions<LocationDbContext> options) => new(options);
}
