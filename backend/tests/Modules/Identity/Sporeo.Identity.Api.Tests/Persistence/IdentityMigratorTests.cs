// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging;
using Sporeo.Identity.Infrastructure;
using Sporeo.Identity.Infrastructure.Persistence;
using Sporeo.Identity.Migrator;
using Sporeo.Testing.Logging;
using Sporeo.Testing.Postgres;

namespace Sporeo.Identity.Api.Tests.Persistence;

/// <summary>
/// The composition of <c>Sporeo.Identity.Migrator</c> on a first run, with the database, the seed and the outbox.
/// </summary>
public sealed class IdentityMigratorTests : IAsyncLifetime
{
    private const string DatabaseName = "Sporeo_Identity_Migrator_Tests";

    public async Task InitializeAsync()
    {
        await PostgresTestDatabase.PrepareDatabaseAsync(DatabaseName);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    // The tests and a first local run start without the database; Aspire and production create it empty beforehand.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InitializeDatabaseAsync_OnFirstRun_ShouldLogNoErrors(bool databaseExists)
    {
        var errors = new ErrorCapturingLoggerProvider();
        await using var provider = CreateServices()
            .AddLogging(logging => logging.AddProvider(errors))
            .BuildServiceProvider();

        if (databaseExists)
        {
            await using var scope = provider.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IdentityDbContext>()
                .GetService<IRelationalDatabaseCreator>().CreateAsync();
        }

        await provider.InitializeDatabaseAsync();

        errors.Messages.Should().BeEmpty();
        await using var checkScope = provider.CreateAsyncScope();
        (await checkScope.ServiceProvider.GetRequiredService<IdentityDbContext>().Database.GetPendingMigrationsAsync())
            .Should().BeEmpty();
    }

    private static IServiceCollection CreateServices()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:identity-db"] = PostgresTestDatabase.CreateConnectionString(DatabaseName),
                ["ConnectionStrings:rabbitmq"] = "amqp://guest:guest@localhost:5672",
                ["Identity:Seed:Enabled"] = "true",
                ["Identity:Seed:AdminEmail"] = "admin@sporeo.local",
                ["Identity:Seed:AdminPassword"] = "Admin123!"
            })
            .Build();

        // The seed of the development administrator runs only in Development, as in the AppHost.
        return new ServiceCollection()
            .AddLogging()
            .AddSingleton<IHostEnvironment>(new HostingEnvironment
            {
                EnvironmentName = Environments.Development,
                ApplicationName = "Sporeo.Identity.Api.Tests",
                ContentRootPath = AppContext.BaseDirectory
            })
            .AddIdentityMigrator(configuration);
    }
}
