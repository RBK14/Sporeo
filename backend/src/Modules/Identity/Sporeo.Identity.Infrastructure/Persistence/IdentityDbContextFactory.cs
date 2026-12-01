// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.EntityFrameworkCore;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;

namespace Sporeo.Identity.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for EF Core tools (<c>dotnet ef migrations</c>).
/// Prefer <c>ConnectionStrings__identity-db</c> when set; otherwise uses a local placeholder
/// that is never used for a live connection during <c>migrations add</c> / <c>script</c>.
/// </summary>
public sealed class IdentityDbContextFactory()
    : PostgresDesignTimeDbContextFactory<IdentityDbContext>("identity-db", "identity", IdentityDbContext.SchemaName)
{
    /// <inheritdoc />
    protected override IdentityDbContext Create(DbContextOptions<IdentityDbContext> options) => new(options);
}
