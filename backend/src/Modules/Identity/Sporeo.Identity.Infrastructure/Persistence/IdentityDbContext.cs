using MassTransit;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OpenIddict.EntityFrameworkCore.Models;
using Sporeo.Identity.Infrastructure.Accounts;

namespace Sporeo.Identity.Infrastructure.Persistence;

/// <summary>
/// EF Core database context for the Identity service: ASP.NET Core Identity accounts and roles,
/// the OpenIddict clients, authorizations and tokens, and the MassTransit inbox and outbox.
/// All its tables live in the <c>identity</c> schema.
/// </summary>
public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options)
    : Microsoft.AspNetCore.Identity.EntityFrameworkCore.IdentityDbContext<User, IdentityRole<Guid>, Guid>(options)
{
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
        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();

        // Identity, OpenIddict and MassTransit map their tables without a schema, so they follow the default one.
        modelBuilder.HasDefaultSchema(IdentitySchema.Name);
    }
}
