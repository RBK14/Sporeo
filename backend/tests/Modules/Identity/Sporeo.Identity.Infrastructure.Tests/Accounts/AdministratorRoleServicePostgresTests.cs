// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Sporeo.BuildingBlocks.Application.Messaging;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Core.Administrators.Abstractions;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Infrastructure.Accounts;
using Sporeo.Identity.Infrastructure.Persistence;
using Sporeo.Identity.Infrastructure.Persistence.Seeding;
using Sporeo.Identity.Infrastructure.Tests.Persistence;
using Sporeo.Testing.Postgres;

namespace Sporeo.Identity.Infrastructure.Tests.Accounts;

/// <summary>
/// Runs the role changes on PostgreSQL: the last administrator check relies on a serializable transaction and the
/// retries of the execution strategy, which the in-memory provider does not have.
/// </summary>
[Collection(IdentityPostgresCollection.Name)]
public sealed class AdministratorRoleServicePostgresTests : IAsyncLifetime
{
    private const string DatabaseName = "Sporeo_Identity_AdministratorRoles_Tests";

    private ServiceProvider _services = null!;

    public async Task InitializeAsync()
    {
        await PostgresTestDatabase.PrepareDatabaseAsync(DatabaseName);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:identity-db"] = PostgresTestDatabase.CreateConnectionString(DatabaseName)
            })
            .Build();

        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(Environments.Development);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(environment);
        // The outbox is not under test here.
        services.AddSingleton(Substitute.For<IEventBus>());
        services.AddDatabase(configuration).AddAccounts(configuration).AddDatabaseSeed(configuration);
        _services = services.BuildServiceProvider();

        await using var scope = _services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<IdentityDatabaseSeeder>().SeedAsync();
    }

    public async Task DisposeAsync() => await _services.DisposeAsync();

    [Fact]
    public async Task GrantAsync_ShouldGrantTheRoleOnce()
    {
        var userId = await CreateAccountAsync(Roles.User);

        var first = await GrantAsync(userId);
        var second = await GrantAsync(userId);

        first.Value.Should().BeTrue();
        second.Value.Should().BeFalse();
        (await GetRolesAsync(userId)).Should().BeEquivalentTo([Roles.Admin, Roles.User]);
    }

    [Fact]
    public async Task GrantAsync_ForMissingAccount_ShouldReturnNotFound()
    {
        (await GrantAsync(Guid.NewGuid())).Error.Should().Be(Errors.Account.NotFound);
    }

    [Fact]
    public async Task RevokeAsync_OfTheOnlyAdministrator_ShouldFailAndKeepTheRole()
    {
        var userId = await CreateAccountAsync(Roles.Admin, Roles.User);

        var result = await RevokeAsync(userId);

        result.Error.Should().Be(Errors.Account.LastAdministrator);
        (await GetRolesAsync(userId)).Should().Contain(Roles.Admin);
    }

    [Fact]
    public async Task RevokeAsync_WhenAnotherAdministratorRemains_ShouldLeaveAnOrdinaryAccount()
    {
        var userId = await CreateAccountAsync(Roles.Admin, Roles.User);
        await CreateAccountAsync(Roles.Admin, Roles.User);

        var result = await RevokeAsync(userId);

        result.Value.Should().BeTrue();
        (await GetRolesAsync(userId)).Should().BeEquivalentTo([Roles.User]);
    }

    [Fact]
    public async Task RevokeAsync_OfAnAccountWithoutTheRole_ShouldChangeNothing()
    {
        var userId = await CreateAccountAsync(Roles.User);

        (await RevokeAsync(userId)).Value.Should().BeFalse();
    }

    [Fact]
    public async Task RevokeAsync_ForMissingAccount_ShouldReturnNotFound()
    {
        (await RevokeAsync(Guid.NewGuid())).Error.Should().Be(Errors.Account.NotFound);
    }

    [Fact]
    public async Task RevokeAsync_OfTheLastTwoAdministratorsAtOnce_ShouldKeepOne()
    {
        var first = await CreateAccountAsync(Roles.Admin, Roles.User);
        var second = await CreateAccountAsync(Roles.Admin, Roles.User);

        // Both read two administrators unless the transaction serializes them.
        var results = await Task.WhenAll(RevokeAsync(first), RevokeAsync(second));

        results.Count(result => result.IsSuccess).Should().Be(1);
        results.Single(result => result.IsFailure).Error.Should().Be(Errors.Account.LastAdministrator);
        (await CountAdministratorsAsync()).Should().Be(1);
    }

    private async Task<Guid> CreateAccountAsync(params string[] roles)
    {
        await using var scope = _services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<IAccountService>().CreateAsync(
            new NewAccount($"user-{Guid.NewGuid():N}@sporeo.local", "Player123", roles, EmailConfirmed: true, "Player"));

        return result.Value;
    }

    private async Task<BuildingBlocks.Domain.Results.Result<bool>> GrantAsync(Guid userId)
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAdministratorRoleService>().GrantAsync(userId);
    }

    private async Task<BuildingBlocks.Domain.Results.Result<bool>> RevokeAsync(Guid userId)
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAdministratorRoleService>().RevokeAsync(userId);
    }

    private async Task<IList<string>> GetRolesAsync(Guid userId)
    {
        await using var scope = _services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();

        return await userManager.GetRolesAsync((await userManager.FindByIdAsync(userId.ToString()))!);
    }

    private async Task<int> CountAdministratorsAsync()
    {
        await using var scope = _services.CreateAsyncScope();
        return (await scope.ServiceProvider.GetRequiredService<UserManager<User>>().GetUsersInRoleAsync(Roles.Admin)).Count;
    }
}
