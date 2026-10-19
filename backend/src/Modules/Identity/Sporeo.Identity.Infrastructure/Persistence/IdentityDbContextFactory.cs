using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Sporeo.Identity.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for EF Core tools (<c>dotnet ef migrations</c>).
/// Prefer <c>ConnectionStrings__identity-db</c> when set; otherwise uses a local placeholder
/// that is never used for a live connection during <c>migrations add</c> / <c>script</c>.
/// </summary>
public sealed class IdentityDbContextFactory : IDesignTimeDbContextFactory<IdentityDbContext>
{
    private const string DesignTimeConnectionString =
        "Server=localhost;Database=Identity;Trusted_Connection=True;TrustServerCertificate=True";

    /// <inheritdoc />
    public IdentityDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__identity-db")
            ?? DesignTimeConnectionString;

        var optionsBuilder = new DbContextOptionsBuilder<IdentityDbContext>();
        optionsBuilder.ConfigureSqlServer(connectionString);

        return new IdentityDbContext(optionsBuilder.Options);
    }
}
