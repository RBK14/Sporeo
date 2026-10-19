using Microsoft.EntityFrameworkCore;

namespace Sporeo.Identity.Infrastructure.Persistence;

/// <summary>
/// EF Core database context for the Identity service.
/// All its tables live in the <c>identity</c> schema.
/// </summary>
public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : DbContext(options)
{
    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(IdentitySchema.Name);
    }
}
