using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Sporeo.Identity.Infrastructure.Profiles.Persistence;

/// <summary>
/// Design-time factory for EF Core tools (<c>dotnet ef migrations --context ProfileDbContext</c>).
/// Prefer <c>ConnectionStrings__identity-db</c> when set; otherwise uses a local placeholder
/// that is never used for a live connection during <c>migrations add</c> / <c>script</c>.
/// </summary>
public sealed class ProfileDbContextFactory : IDesignTimeDbContextFactory<ProfileDbContext>
{
    private const string DesignTimeConnectionString =
        "Server=localhost;Database=Identity;Trusted_Connection=True;TrustServerCertificate=True";

    /// <inheritdoc />
    public ProfileDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__identity-db")
            ?? DesignTimeConnectionString;

        var optionsBuilder = new DbContextOptionsBuilder<ProfileDbContext>();
        optionsBuilder.ConfigureProfileSqlServer(connectionString);

        return new ProfileDbContext(optionsBuilder.Options);
    }
}
