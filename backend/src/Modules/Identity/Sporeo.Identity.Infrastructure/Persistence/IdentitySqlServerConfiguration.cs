using Microsoft.EntityFrameworkCore;

namespace Sporeo.Identity.Infrastructure.Persistence;

/// <summary>
/// Shared SQL Server configuration for runtime DI and EF Core design-time tooling.
/// </summary>
internal static class IdentitySqlServerConfiguration
{
    /// <summary>
    /// Applies the Identity SQL Server provider options (migrations history, retries).
    /// </summary>
    public static void ConfigureSqlServer(
        this DbContextOptionsBuilder optionsBuilder,
        string connectionString)
    {
        optionsBuilder.UseSqlServer(connectionString, sqlOptions =>
        {
            sqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", IdentitySchema.Name);

            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(5),
                errorNumbersToAdd: null);
        });
    }
}
