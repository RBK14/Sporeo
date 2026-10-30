using Microsoft.EntityFrameworkCore;

namespace Sporeo.Location.Infrastructure.Persistence;

/// <summary>
/// Shared PostgreSQL configuration for runtime DI and EF Core design-time tooling.
/// </summary>
internal static class LocationDatabaseConfiguration
{
    /// <summary>
    /// Applies the Location PostgreSQL provider options (retries).
    /// </summary>
    public static void ConfigureDatabase(
        this DbContextOptionsBuilder optionsBuilder,
        string connectionString)
    {
        optionsBuilder.UseNpgsql(connectionString, npgsql =>
        {
            npgsql.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(5),
                errorCodesToAdd: null);
        });
    }
}
