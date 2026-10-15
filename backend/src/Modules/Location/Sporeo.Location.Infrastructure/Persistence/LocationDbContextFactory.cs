using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Sporeo.Location.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for EF Core tools (<c>dotnet ef migrations</c>).
/// Prefer <c>ConnectionStrings__location-db</c> when set; otherwise uses a local placeholder
/// that is never used for a live connection during <c>migrations add</c> / <c>script</c>.
/// </summary>
public sealed class LocationDbContextFactory : IDesignTimeDbContextFactory<LocationDbContext>
{
    private const string DesignTimeConnectionString =
        "Server=localhost;Database=Location;Trusted_Connection=True;TrustServerCertificate=True";

    /// <inheritdoc />
    public LocationDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__location-db")
            ?? DesignTimeConnectionString;

        var optionsBuilder = new DbContextOptionsBuilder<LocationDbContext>();
        optionsBuilder.ConfigureLocationSqlServer(connectionString);

        return new LocationDbContext(optionsBuilder.Options);
    }
}
