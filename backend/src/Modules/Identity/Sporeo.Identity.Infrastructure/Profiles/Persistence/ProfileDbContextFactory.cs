// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.EntityFrameworkCore;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;

namespace Sporeo.Identity.Infrastructure.Profiles.Persistence;

/// <summary>
/// Design-time factory for EF Core tools (<c>dotnet ef migrations --context ProfileDbContext</c>).
/// Prefer <c>ConnectionStrings__identity-db</c> when set; otherwise uses a local placeholder
/// that is never used for a live connection during <c>migrations add</c> / <c>script</c>.
/// The profiles share the Identity database for now, with the history of their migrations in the profile schema.
/// </summary>
public sealed class ProfileDbContextFactory()
    : PostgresDesignTimeDbContextFactory<ProfileDbContext>("identity-db", "identity", ProfileDbContext.SchemaName)
{
    /// <inheritdoc />
    protected override ProfileDbContext Create(DbContextOptions<ProfileDbContext> options) => new(options);
}
