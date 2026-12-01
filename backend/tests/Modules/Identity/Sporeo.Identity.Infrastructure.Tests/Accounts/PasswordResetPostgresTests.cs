// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Sporeo.BuildingBlocks.Application.Messaging;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Core.Passwords.Abstractions;
using Sporeo.Identity.Infrastructure.Persistence;
using Sporeo.Identity.Infrastructure.Persistence.Seeding;
using Sporeo.Identity.Infrastructure.Tests.Persistence;
using Sporeo.Testing.Postgres;

namespace Sporeo.Identity.Infrastructure.Tests.Accounts;

/// <summary>
/// Runs the password reset on PostgreSQL with two separate service providers, as a restart or a second instance of
/// the service would: a link issued by one must work on the other, because the Data Protection keys are in the database.
/// </summary>
[Collection(IdentityPostgresCollection.Name)]
public sealed class PasswordResetPostgresTests : IAsyncLifetime
{
    private const string DatabaseName = "Sporeo_Identity_PasswordReset_Tests";
    private const string Email = "player@sporeo.local";

    // Built in InitializeAsync: the connection string exists only once the container has started.
    private IConfiguration _configuration = null!;

    public async Task InitializeAsync()
    {
        await PostgresTestDatabase.PrepareDatabaseAsync(DatabaseName);

        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:identity-db"] = PostgresTestDatabase.CreateConnectionString(DatabaseName)
            })
            .Build();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task ResetPasswordAsync_WithTokenFromAnotherInstance_ShouldSucceed()
    {
        Guid userId;
        string token;

        await using (var first = CreateProvider())
        {
            await using var scope = first.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Database.MigrateAsync();
            await scope.ServiceProvider.GetRequiredService<IdentityDatabaseSeeder>().SeedAsync();
            userId = (await scope.ServiceProvider.GetRequiredService<IAccountService>()
                .CreateAsync(new NewAccount(Email, "Player123", [Roles.User], EmailConfirmed: true, "Player"))).Value;

            token = (await scope.ServiceProvider.GetRequiredService<IPasswordResetService>().CreateTokenAsync(Email))!.Token;
        }

        await using var second = CreateProvider();
        await using var secondScope = second.CreateAsyncScope();

        (await secondScope.ServiceProvider.GetRequiredService<IdentityDbContext>().DataProtectionKeys.CountAsync())
            .Should().BeGreaterThan(0);

        var result = await secondScope.ServiceProvider.GetRequiredService<IPasswordResetService>()
            .ResetPasswordAsync(userId, token, "NewPlayer123");

        result.IsSuccess.Should().BeTrue();
    }

    private ServiceProvider CreateProvider()
    {
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(Environments.Development);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(environment);
        services.AddSingleton(Substitute.For<IEventBus>());
        services
            .AddDatabase(_configuration)
            .AddAccounts(_configuration)
            .AddDatabaseSeed(_configuration)
            .AddAccountTokens(_configuration, environment);

        return services.BuildServiceProvider();
    }
}
