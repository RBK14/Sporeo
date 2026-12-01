// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Sporeo.BuildingBlocks.Application.Messaging;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Infrastructure.Accounts;
using Sporeo.Identity.Infrastructure.Persistence;
using Sporeo.Identity.Infrastructure.Persistence.Seeding;
using Sporeo.Identity.Infrastructure.Tests.Persistence;
using Sporeo.Testing.Postgres;

namespace Sporeo.Identity.Infrastructure.Tests.Accounts;

/// <summary>
/// Runs the account store on PostgreSQL, where unique indexes and transactions behave as in production.
/// </summary>
[Collection(IdentityPostgresCollection.Name)]
public sealed class AccountServicePostgresTests : IAsyncLifetime
{
    private const string DatabaseName = "Sporeo_Identity_Accounts_Tests";
    private const string Email = "player@sporeo.local";

    private ServiceProvider _provider = null!;

    public async Task InitializeAsync()
    {
        await PostgresTestDatabase.PrepareDatabaseAsync(DatabaseName);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:identity-db"] = PostgresTestDatabase.CreateConnectionString(DatabaseName)
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Substitute.For<IHostEnvironment>());
        services.AddSingleton(Substitute.For<IEventBus>());
        services.AddDatabase(configuration).AddAccounts(configuration).AddDatabaseSeed(configuration);

        // Without the user validator the duplicate address is caught only by the unique index, as when two requests
        // for the same address pass the validator at the same time.
        services.RemoveAll<IUserValidator<User>>();

        _provider = services.BuildServiceProvider();

        await using var scope = _provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<IdentityDatabaseSeeder>().SeedAsync();
    }

    public async Task DisposeAsync() => await _provider.DisposeAsync();

    [Fact]
    public async Task CreateAsync_WhenUniqueIndexRejectsTheAddress_ShouldReturnEmailTaken()
    {
        (await CreateAsync()).IsSuccess.Should().BeTrue();

        var duplicate = await CreateAsync();

        duplicate.Error.Should().Be(Errors.Account.EmailTaken);
        await using var scope = _provider.CreateAsyncScope();
        (await scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Users.CountAsync()).Should().Be(1);
    }

    private async Task<Result<Guid>> CreateAsync()
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAccountService>()
            .CreateAsync(new NewAccount(Email, "Player123", [Roles.User], EmailConfirmed: true, "Player"));
    }
}
