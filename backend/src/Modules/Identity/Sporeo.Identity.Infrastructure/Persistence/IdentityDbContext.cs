// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OpenIddict.EntityFrameworkCore.Models;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Conversions;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;
using Sporeo.Identity.Infrastructure.Accounts;

namespace Sporeo.Identity.Infrastructure.Persistence;

/// <summary>
/// EF Core database context for the Identity service: ASP.NET Core Identity accounts and roles,
/// the OpenIddict clients, authorizations and tokens, the MassTransit inbox and outbox, and the Data Protection keys
/// that protect the one-time account tokens, such as password reset links.
/// All its tables live in the <c>identity</c> schema.
/// </summary>
public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options)
    : Microsoft.AspNetCore.Identity.EntityFrameworkCore.IdentityDbContext<User, IdentityRole<Guid>, Guid>(options),
        IDataProtectionKeyContext
{
    /// <summary>
    /// The database schema of the Identity accounts and tokens. It also holds the migrations history, so other
    /// contexts in the same database keep a migrations history of their own.
    /// </summary>
    internal const string SchemaName = "identity";

    /// <summary>
    /// Gets the Data Protection key ring. Kept in the database, so a restart or another instance of the service can
    /// still read the links already sent.
    /// </summary>
    public DbSet<DataProtectionKey> DataProtectionKeys { get; set; } = null!;

    /// <inheritdoc />
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        // PostgreSQL keeps only the instant; a lockout end with a local offset is stored in UTC instead of failing.
        configurationBuilder.UseUtcDateTimeOffsets();
    }

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Mapped here rather than on the options, so the design-time factory sees the same model as the service.
        modelBuilder.UseOpenIddict<Guid>();

        // Sessions are revoked and deleted by subject (sign-out everywhere, password reset, account deletion).
        // OpenIddict indexes Subject only behind ApplicationId, so such a query would scan the whole table.
        modelBuilder.Entity<OpenIddictEntityFrameworkCoreToken<Guid>>()
            .HasIndex(token => token.Subject);
        modelBuilder.Entity<OpenIddictEntityFrameworkCoreAuthorization<Guid>>()
            .HasIndex(authorization => authorization.Subject);

        // The MassTransit outbox: the registration event is saved in the same transaction as the account.
        // The inbox state is part of the same mapping and serves the consumers of this service.
        modelBuilder.AddTransactionalOutboxEntities();

        // Identity, OpenIddict, MassTransit and Data Protection map their tables without a schema,
        // so they follow the default one.
        modelBuilder.HasDefaultSchema(SchemaName);

        // Identity and OpenIddict name their tables and some indexes explicitly (AspNetUsers, EmailIndex), which the
        // naming convention does not rewrite; this renames them in snake_case like every other name.
        modelBuilder.UseSnakeCaseForExplicitNames();
    }
}
