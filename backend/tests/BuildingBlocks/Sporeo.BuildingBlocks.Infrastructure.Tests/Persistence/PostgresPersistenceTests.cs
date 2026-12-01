// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Sporeo.BuildingBlocks.Application.Abstractions.Data;
using Sporeo.BuildingBlocks.Infrastructure.Persistence.Postgres;

namespace Sporeo.BuildingBlocks.Infrastructure.Tests.Persistence;

/// <summary>
/// The registrations of the PostgreSQL helpers. Nothing here opens a connection, so no database is needed.
/// </summary>
public sealed class PostgresPersistenceTests
{
    private const string ConnectionStringName = "test-db";
    private const string ConnectionString = "Host=localhost;Database=test;Username=postgres;Password=postgres";

    [Fact]
    public void AddPostgresDbContext_WithoutConnectionString_ShouldFailAtRegistration()
    {
        var act = () => new ServiceCollection().AddPostgresDbContext<TestDbContext>(CreateConfiguration(null), ConnectionStringName);

        act.Should().Throw<InvalidOperationException>().WithMessage($"*'{ConnectionStringName}'*");
    }

    [Fact]
    public void AddPostgresDbContext_ShouldApplyThePostgresOptionsThenTheHooks()
    {
        var npgsqlConfigured = false;
        var interceptor = new TestInterceptor();

        using var provider = new ServiceCollection()
            .AddSingleton(interceptor)
            .AddPostgresDbContext<TestDbContext>(
                CreateConfiguration(ConnectionString),
                ConnectionStringName,
                migrationsHistorySchema: "test",
                configure: (serviceProvider, options) =>
                    options.AddInterceptors(serviceProvider.GetRequiredService<TestInterceptor>()),
                configureNpgsql: _ => npgsqlConfigured = true)
            .BuildServiceProvider();

        using var scope = provider.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<DbContextOptions<TestDbContext>>();

        var npgsql = RelationalOptionsExtension.Extract(options);
        npgsql.ConnectionString.Should().Be(ConnectionString);
        npgsql.MigrationsHistoryTableSchema.Should().Be("test");
        npgsql.ExecutionStrategyFactory.Should().NotBeNull("the retrying execution strategy is part of the standard");
        npgsqlConfigured.Should().BeTrue();
        options.FindExtension<CoreOptionsExtension>()!.Interceptors.Should().Contain(interceptor);
    }

    [Fact]
    public void IsUniqueKeyViolation_ShouldFindTheViolationAnywhereInTheChain()
    {
        var violation = CreatePostgresException(PostgresErrorCodes.UniqueViolation);

        PostgresErrors.IsUniqueKeyViolation(violation).Should().BeTrue();
        PostgresErrors.IsUniqueKeyViolation(new DbUpdateException("save", violation)).Should().BeTrue();
        PostgresErrors.IsUniqueKeyViolation(
            new InvalidOperationException("retry", new DbUpdateException("save", violation))).Should().BeTrue();
    }

    [Fact]
    public void IsUniqueKeyViolation_WithAnotherError_ShouldReturnFalse()
    {
        var foreignKey = CreatePostgresException(PostgresErrorCodes.ForeignKeyViolation);

        PostgresErrors.IsUniqueKeyViolation(new DbUpdateException("save", foreignKey)).Should().BeFalse();
        PostgresErrors.IsUniqueKeyViolation(new DbUpdateException("save")).Should().BeFalse();
    }

    [Fact]
    public async Task AddPostgresSqlConnectionFactory_ShouldCreateConnectionsFromTheContainerOwnedDataSource()
    {
        var provider = new ServiceCollection()
            .AddPostgresSqlConnectionFactory(CreateConfiguration(ConnectionString), ConnectionStringName)
            .BuildServiceProvider();

        var factory = provider.GetRequiredService<ISqlConnectionFactory>();
        var dataSource = provider.GetRequiredKeyedService<NpgsqlDataSource>(ConnectionStringName);

        using (var connection = factory.CreateConnection())
        {
            connection.Should().BeOfType<NpgsqlConnection>()
                .Which.ConnectionString.Should().Contain("Database=test");
        }

        provider.GetService<NpgsqlDataSource>().Should().BeNull("the data source is keyed by its connection string");

        await provider.DisposeAsync();

        // A disposed data source refuses before it reaches the network, so no server is needed.
        var afterDispose = async () => await dataSource.OpenConnectionAsync();
        await afterDispose.Should().ThrowAsync<ObjectDisposedException>("the container owns and disposes the data source");
    }

    [Fact]
    public void AddPostgresSqlConnectionFactory_WithoutConnectionString_ShouldFailAtRegistration()
    {
        var act = () => new ServiceCollection().AddPostgresSqlConnectionFactory(CreateConfiguration(null), ConnectionStringName);

        act.Should().Throw<InvalidOperationException>().WithMessage($"*'{ConnectionStringName}'*");
    }

    private static IConfiguration CreateConfiguration(string? connectionString) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"ConnectionStrings:{ConnectionStringName}"] = connectionString
            })
            .Build();

    private static PostgresException CreatePostgresException(string sqlState) =>
        new("message", "ERROR", "ERROR", sqlState);

    private sealed class TestDbContext(DbContextOptions<TestDbContext> options) : DbContext(options);

    private sealed class TestInterceptor : SaveChangesInterceptor;
}
