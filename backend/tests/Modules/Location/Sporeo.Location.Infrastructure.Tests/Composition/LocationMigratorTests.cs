using System.Collections.Concurrent;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sporeo.Location.Infrastructure.Persistence;
using Sporeo.Location.Infrastructure.Tests.Infrastructure;
using Sporeo.Location.Migrator;
using Sporeo.Testing.Postgres;

namespace Sporeo.Location.Infrastructure.Tests.Composition;

/// <summary>
/// The composition of <c>Sporeo.Location.Migrator</c>: the database alone, without the bus or the providers.
/// </summary>
[Collection(LocationPostgresCollection.Name)]
public sealed class LocationMigratorTests : IAsyncLifetime
{
    private const string DatabaseName = "Sporeo_Location_Migrator_Tests";

    public async Task InitializeAsync()
    {
        await PostgresTestDatabase.EnsureAvailableAsync();
        await PostgresTestDatabase.RecreateDatabaseAsync(DatabaseName);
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
            await scope.ServiceProvider.GetRequiredService<LocationDbContext>()
                .GetService<IRelationalDatabaseCreator>().CreateAsync();
        }

        await provider.InitializeDatabaseAsync();

        errors.Messages.Should().BeEmpty();
    }

    private static IServiceCollection CreateServices()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:location-db"] = PostgresTestDatabase.CreateConnectionString(DatabaseName)
            })
            .Build();

        return new ServiceCollection()
            .AddLogging()
            .AddLocationMigrator(configuration);
    }

    private sealed class ErrorCapturingLoggerProvider : ILoggerProvider
    {
        private readonly ConcurrentQueue<string> _messages = new();

        public IReadOnlyList<string> Messages => _messages.ToArray();

        public ILogger CreateLogger(string categoryName) => new ErrorCapturingLogger(categoryName, _messages);

        public void Dispose()
        {
        }

        private sealed class ErrorCapturingLogger(string categoryName, ConcurrentQueue<string> messages) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                if (IsEnabled(logLevel))
                    messages.Enqueue($"{categoryName}: {formatter(state, exception)}");
            }
        }
    }
}
