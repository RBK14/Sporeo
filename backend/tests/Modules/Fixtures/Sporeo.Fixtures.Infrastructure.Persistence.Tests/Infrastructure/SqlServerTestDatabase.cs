using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.Fixtures.Application;
using Sporeo.Fixtures.Infrastructure.Persistence;
using SharedDatabase = Sporeo.Testing.SqlServer.SqlServerTestDatabase;

namespace Sporeo.Fixtures.Infrastructure.Persistence.Tests;

/// <summary>
/// Fixtures-specific setup on top of the shared <see cref="SharedDatabase"/>: a migrated database behind
/// the persistence services.
/// </summary>
internal static class SqlServerTestDatabase
{
    public static string CreateConnectionString(string databaseName) =>
        SharedDatabase.CreateConnectionString(databaseName);

    public static async Task<ServiceProvider> CreateInitializedProviderAsync(
        string databaseName,
        IReadOnlyDictionary<string, string?>? settings = null)
    {
        await SharedDatabase.EnsureAvailableAsync();
        await SharedDatabase.RecreateDatabaseAsync(databaseName);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:fixtures-db"] = CreateConnectionString(databaseName)
            })
            .AddInMemoryCollection(settings ?? new Dictionary<string, string?>())
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication();
        services.AddPersistence(configuration);

        var provider = services.BuildServiceProvider();
        await provider.InitializeDatabaseAsync();
        return provider;
    }
}
