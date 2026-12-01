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
using Sporeo.Identity.Infrastructure.Accounts;
using Sporeo.Identity.Infrastructure.Persistence;
using Sporeo.Identity.Infrastructure.Tests.Persistence;
using Sporeo.Testing.Postgres;

namespace Sporeo.Identity.Infrastructure.Tests.Accounts;

/// <summary>
/// Runs the concurrency retry of account writes on PostgreSQL, where the concurrency stamp is checked by the update itself.
/// </summary>
[Collection(IdentityPostgresCollection.Name)]
public sealed class IdentityConcurrencyTests : IAsyncLifetime
{
    private const string DatabaseName = "Sporeo_Identity_Concurrency_Tests";

    private static readonly IdentityResult ConcurrencyFailure =
        IdentityResult.Failed(new IdentityErrorDescriber().ConcurrencyFailure());

    private ServiceProvider _provider = null!;
    private AsyncServiceScope _scope;
    private IdentityDbContext _dbContext = null!;
    private User _user = null!;

    public async Task InitializeAsync()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:identity-db"] = await PostgresTestDatabase.PrepareDatabaseAsync(DatabaseName)
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Substitute.For<IHostEnvironment>());
        services.AddSingleton(Substitute.For<IEventBus>());
        services.AddDatabase(configuration).AddAccounts(configuration);
        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });

        _scope = _provider.CreateAsyncScope();
        _dbContext = _scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        await _dbContext.Database.MigrateAsync();

        var userManager = _scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        _user = new User { UserName = "player@sporeo.local", Email = "player@sporeo.local" };
        (await userManager.CreateAsync(_user)).Succeeded.Should().BeTrue();
    }

    public async Task DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _provider.DisposeAsync();
    }

    [Fact]
    public async Task WriteAsync_AfterConcurrencyFailure_ShouldReloadAndRetry()
    {
        // Another request changes the account behind the tracked entity.
        await using (var other = _provider.CreateAsyncScope())
        {
            var userManager = other.ServiceProvider.GetRequiredService<UserManager<User>>();
            var stored = await userManager.FindByIdAsync(_user.Id.ToString());
            await userManager.AccessFailedAsync(stored!);
        }

        var calls = 0;
        await IdentityConcurrency.WriteAsync(
            _dbContext,
            _user,
            () => Task.FromResult(++calls == 1 ? ConcurrencyFailure : IdentityResult.Success),
            "Test write");

        calls.Should().Be(2);
        _user.AccessFailedCount.Should().Be(1, "the retry runs on the account read again");
    }

    [Fact]
    public async Task WriteAsync_OnOtherFailure_ShouldThrowWithoutRetry()
    {
        var calls = 0;

        var act = () => IdentityConcurrency.WriteAsync(
            _dbContext,
            _user,
            () =>
            {
                calls++;
                return Task.FromResult(IdentityResult.Failed(new IdentityErrorDescriber().DefaultError()));
            },
            "Test write");

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("Test write failed*");
        calls.Should().Be(1);
    }

    [Fact]
    public async Task WriteAsync_WhenConflictsPersist_ShouldThrowAfterTenAttempts()
    {
        var calls = 0;

        var act = () => IdentityConcurrency.WriteAsync(
            _dbContext,
            _user,
            () =>
            {
                calls++;
                return Task.FromResult(ConcurrencyFailure);
            },
            "Test write");

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*kept conflicting*");
        calls.Should().Be(10);
    }
}
