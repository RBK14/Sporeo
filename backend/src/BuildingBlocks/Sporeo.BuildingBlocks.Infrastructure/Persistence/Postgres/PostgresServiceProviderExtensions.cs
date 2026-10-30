using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;

/// <summary>
/// Migrates the PostgreSQL contexts registered in a service provider, typically from a migrator at startup.
/// </summary>
public static class PostgresServiceProviderExtensions
{
    /// <summary>
    /// Resolves <typeparamref name="TContext"/> in a scope of its own and applies its migrations with
    /// <see cref="PostgresDatabaseFacadeExtensions.MigratePostgresAsync"/>.
    /// </summary>
    /// <typeparam name="TContext">The context to migrate.</typeparam>
    /// <param name="serviceProvider">The root service provider.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when the migrations have been applied.</returns>
    public static async Task MigratePostgresAsync<TContext>(
        this IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
        where TContext : DbContext
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);

        await using var scope = serviceProvider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TContext>();

        await dbContext.Database.MigratePostgresAsync(cancellationToken);
    }
}
