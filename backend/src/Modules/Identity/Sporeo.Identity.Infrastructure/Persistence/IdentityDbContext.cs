using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sporeo.Identity.Infrastructure.Accounts;

namespace Sporeo.Identity.Infrastructure.Persistence;

/// <summary>
/// EF Core database context for the Identity service: ASP.NET Core Identity accounts and roles,
/// and the OpenIddict clients, authorizations and tokens. All its tables live in the <c>identity</c> schema.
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

        // Identity and OpenIddict map their tables without a schema, so they follow the default one.
        modelBuilder.HasDefaultSchema(IdentitySchema.Name);
    }
}
