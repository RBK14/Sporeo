using Microsoft.EntityFrameworkCore;

namespace Sporeo.Identity.Infrastructure.Profiles.Persistence;

/// <summary>
/// Shared SQL Server configuration of <see cref="ProfileDbContext"/> for runtime DI and EF Core design-time tooling.
/// It mirrors the Identity one on purpose, so it moves together with the profiles.
/// </summary>
internal static class ProfileSqlServerConfiguration
{
    /// <summary>
    /// Applies the profile SQL Server provider options (migrations history, retries).
    /// </summary>
    public static void ConfigureProfileSqlServer(
        this DbContextOptionsBuilder optionsBuilder,
        string connectionString)
    {
        optionsBuilder.UseSqlServer(connectionString, sqlOptions =>
        {
            sqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", ProfileSchema.Name);

            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(5),
                errorNumbersToAdd: null);
        });
    }
}
