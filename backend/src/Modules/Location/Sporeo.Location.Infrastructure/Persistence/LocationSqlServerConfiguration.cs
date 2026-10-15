using Microsoft.EntityFrameworkCore;

namespace Sporeo.Location.Infrastructure.Persistence;

/// <summary>
/// Shared SQL Server configuration for runtime DI and EF Core design-time tooling.
/// </summary>
internal static class LocationSqlServerConfiguration
{
    /// <summary>
    /// Applies the Location SQL Server provider options (migrations history, retries).
    /// </summary>
    public static void ConfigureLocationSqlServer(
        this DbContextOptionsBuilder optionsBuilder,
        string connectionString)
    {
        optionsBuilder.UseSqlServer(connectionString, sqlOptions =>
        {
            sqlOptions.MigrationsHistoryTable("__EFMigrationsHistory");

            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(5),
                errorNumbersToAdd: null);
        });
    }
}
