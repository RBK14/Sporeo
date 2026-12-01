// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NSubstitute;
using Sporeo.BuildingBlocks.Application.Messaging;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Infrastructure.Accounts;
using Sporeo.Identity.Infrastructure.Persistence;
using Sporeo.Identity.Infrastructure.Persistence.Seeding;
using Sporeo.Testing.Postgres;

namespace Sporeo.Identity.Infrastructure.Tests.Persistence;

/// <summary>
/// Runs the seed of the roles and the development administrator on PostgreSQL, each test on a freshly migrated database.
/// </summary>
[Collection(IdentityPostgresCollection.Name)]
public sealed class IdentityDatabaseSeederTests
{
    private const string DatabaseName = "Sporeo_Identity_Seeder_Tests";

    [Fact]
    public async Task SeedAsync_WhenSeedDisabled_ShouldCreateRolesOnly()
    {
        await using var provider = await CreateProviderAsync();

        await SeedAsync(provider);

        await using var scope = provider.CreateAsyncScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();

        roleManager.Roles.Select(role => role.Name).Should().BeEquivalentTo(Roles.All);
        userManager.Users.Should().BeEmpty();
    }

    [Fact]
    public async Task SeedAsync_WhenSeedEnabled_ShouldCreateConfirmedAdminWithAdminAndUserRoles()
    {
        await using var provider = await CreateProviderAsync(SeedEnabled());

        await SeedAsync(provider);

        await using var scope = provider.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var admin = await userManager.FindByEmailAsync(TestAccounts.AdminEmail);

        admin.Should().NotBeNull();
        admin!.EmailConfirmed.Should().BeTrue();
        admin.UserName.Should().Be(TestAccounts.AdminEmail);
        (await userManager.GetRolesAsync(admin)).Should().BeEquivalentTo(Roles.Admin, Roles.User);
        (await userManager.CheckPasswordAsync(admin, TestAccounts.AdminPassword)).Should().BeTrue();
    }

    [Fact]
    public async Task SeedAsync_RunTwice_ShouldNotDuplicateRolesOrAccounts()
    {
        await using var provider = await CreateProviderAsync(SeedEnabled());

        await SeedAsync(provider);
        await SeedAsync(provider);

        await using var scope = provider.CreateAsyncScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();

        roleManager.Roles.Should().HaveCount(Roles.All.Count);
        userManager.Users.Should().ContainSingle();
    }

    [Fact]
    public async Task SeedAsync_WhenAdminExists_ShouldKeepItsPasswordAndRoles()
    {
        await using var provider = await CreateProviderAsync(SeedEnabled());
        await SeedAsync(provider);

        await using (var scope = provider.CreateAsyncScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var admin = (await userManager.FindByEmailAsync(TestAccounts.AdminEmail))!;
            await userManager.ChangePasswordAsync(admin, TestAccounts.AdminPassword, "Changed123!");
            await userManager.RemoveFromRoleAsync(admin, Roles.User);
        }

        await SeedAsync(provider);

        await using (var scope = provider.CreateAsyncScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var admin = (await userManager.FindByEmailAsync(TestAccounts.AdminEmail))!;

            (await userManager.CheckPasswordAsync(admin, "Changed123!")).Should().BeTrue();
            (await userManager.GetRolesAsync(admin)).Should().BeEquivalentTo(Roles.Admin);
        }
    }

    [Fact]
    public async Task SeedAsync_WhenSeedEnabledOutsideDevelopment_ShouldThrowBeforeCreatingTheAdmin()
    {
        await using var provider = await CreateProviderAsync(SeedEnabled(), Environments.Production);

        var act = () => SeedAsync(provider);

        await act.Should().ThrowAsync<OptionsValidationException>();
        await using var scope = provider.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<UserManager<User>>().Users.Should().BeEmpty();
    }

    [Fact]
    public async Task SeedAsync_WhenAdminPasswordBreaksTheRules_ShouldThrowWithoutTheCredentials()
    {
        await using var provider = await CreateProviderAsync(SeedEnabled(password: "weak"));

        var act = () => SeedAsync(provider);

        var exception = (await act.Should().ThrowAsync<InvalidOperationException>()).Which;
        exception.Message.Should().NotContain(TestAccounts.AdminEmail).And.NotContain("weak");
    }

    private static async Task<ServiceProvider> CreateProviderAsync(
        IDictionary<string, string?>? settings = null,
        string environmentName = "Development")
    {
        var connectionString = await PostgresTestDatabase.PrepareDatabaseAsync(DatabaseName);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:identity-db"] = connectionString })
            .AddInMemoryCollection(settings ?? new Dictionary<string, string?>())
            .Build();

        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(environmentName);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(environment);
        // The registration events of the seeded administrator are covered by AccountServiceOutboxPostgresTests.
        services.AddSingleton(Substitute.For<IEventBus>());
        services.AddDatabase(configuration).AddAccounts(configuration).AddDatabaseSeed(configuration);

        var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Database.MigrateAsync();

        return provider;
    }

    private static Dictionary<string, string?> SeedEnabled(string? password = TestAccounts.AdminPassword) => new()
    {
        ["Identity:Seed:Enabled"] = "true",
        ["Identity:Seed:AdminEmail"] = TestAccounts.AdminEmail,
        ["Identity:Seed:AdminPassword"] = password
    };

    private static async Task SeedAsync(IServiceProvider provider)
    {
        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IdentityDatabaseSeeder>().SeedAsync();
    }
}
