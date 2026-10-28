using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.Location.Infrastructure.Persistence;
using Sporeo.Location.Infrastructure.Tests.Infrastructure;
using Sporeo.Location.Migrator;
using Sporeo.Testing.SqlServer;

namespace Sporeo.Location.Infrastructure.Tests.Composition;

/// <summary>
/// The composition of <c>Sporeo.Location.Migrator</c>: the database alone, without the bus or the providers.
/// </summary>
[Collection(LocationSqlServerCollection.Name)]
public sealed class LocationMigratorTests : IAsyncLifetime
{
    private const string DatabaseName = "Sporeo_Location_Migrator_Tests";

    public async Task InitializeAsync()
    {
        await SqlServerTestDatabase.EnsureAvailableAsync();
        await SqlServerTestDatabase.RecreateDatabaseAsync(DatabaseName);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    // The migrator validates every registration on build in Development, so one needing something outside its
    // composition would stop it before it migrates anything.
    [Fact]
    public async Task AddLocationMigrator_ShouldResolveEveryRegistrationOnItsOwn()
    {
        var build = () => CreateServices().BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });

        await using var provider = build.Should().NotThrow().Subject;
    }

    [Fact]
    public async Task InitializeDatabaseAsync_OnEmptyDatabase_ShouldApplyEveryMigration()
    {
        await using var provider = CreateServices().BuildServiceProvider();

        await provider.InitializeDatabaseAsync();

        await using var scope = provider.CreateAsyncScope();
        (await scope.ServiceProvider.GetRequiredService<LocationDbContext>().Database.GetPendingMigrationsAsync())
            .Should().BeEmpty();
    }

    private static IServiceCollection CreateServices()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:location-db"] = SqlServerTestDatabase.CreateConnectionString(DatabaseName)
            })
            .Build();

        return new ServiceCollection()
            .AddLogging()
            .AddLocationMigrator(configuration);
    }
}
