// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Microsoft.EntityFrameworkCore;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Conversions;
using Sporeo.Identity.Core.Profiles.Model;

namespace Sporeo.Identity.Infrastructure.Profiles.Persistence;

/// <summary>
/// EF Core database context for the user profiles. All its tables live in the <c>profile</c> schema.
/// </summary>
/// <remarks>
/// The profiles are meant to move to a future users service. They share the Identity database for now, but nothing
/// ties them to the accounts: no foreign key to <c>identity.asp_net_users</c>, only the <c>UserId</c>, and a migrations
/// history of their own.
/// </remarks>
public sealed class ProfileDbContext(DbContextOptions<ProfileDbContext> options) : DbContext(options)
{
    /// <summary>
    /// The database schema of the user profiles. It also holds the migrations history of this context, kept apart
    /// from the Identity one so the profiles can move to a database of their own.
    /// </summary>
    internal const string SchemaName = "profile";

    /// <summary>
    /// The user profiles.
    /// </summary>
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();

    /// <inheritdoc />
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // PostgreSQL keeps only the instant; a date with a local offset is stored in UTC instead of failing the save.
        configurationBuilder.UseUtcDateTimeOffsets();
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(SchemaName);
        modelBuilder.ApplyConfiguration(new UserProfileConfiguration());
    }
}
