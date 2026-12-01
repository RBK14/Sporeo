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
using OpenIddict.Abstractions;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Core.Sessions.Abstractions;
using Sporeo.Identity.Infrastructure.Accounts;
using Sporeo.Identity.Infrastructure.Persistence;
using Sporeo.Identity.Infrastructure.Persistence.Seeding;
using Sporeo.Identity.Infrastructure.Tests.Persistence;
using Sporeo.Testing.Postgres;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Sporeo.Identity.Infrastructure.Tests.Sessions;

/// <summary>
/// Runs the session revocation on PostgreSQL: OpenIddict revokes by subject with bulk updates,
/// which the EF Core in-memory provider does not support.
/// </summary>
[Collection(IdentityPostgresCollection.Name)]
public sealed class SessionRevokerTests : IAsyncLifetime
{
    private const string DatabaseName = "Sporeo_Identity_Sessions_Tests";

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
        services.AddDatabase(configuration).AddAccounts(configuration).AddTokenStore().AddDatabaseSeed(configuration);

        _provider = services.BuildServiceProvider();

        await using var scope = _provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<IdentityDatabaseSeeder>().SeedAsync();
    }

    public async Task DisposeAsync() => await _provider.DisposeAsync();

    [Fact]
    public async Task RevokeAllAsync_ShouldRevokeTheSessionsOfTheUserOnly()
    {
        var userId = await CreateUserAsync("player@sporeo.local");
        var otherId = await CreateUserAsync("other@sporeo.local");
        await CreateSessionAsync(userId);
        await CreateSessionAsync(userId);
        await CreateSessionAsync(otherId);
        var stampBefore = await GetSecurityStampAsync(userId);
        var otherStampBefore = await GetSecurityStampAsync(otherId);

        await RevokeAllAsync(userId);

        (await GetStatusesAsync(userId)).Should().OnlyContain(status => status == Statuses.Revoked).And.HaveCount(4);
        (await GetStatusesAsync(otherId)).Should().OnlyContain(status => status == Statuses.Valid).And.HaveCount(2);
        (await GetSecurityStampAsync(userId)).Should().NotBe(stampBefore);
        (await GetSecurityStampAsync(otherId)).Should().Be(otherStampBefore);
    }

    [Fact]
    public async Task RevokeAllAsync_ForUnknownUser_ShouldComplete()
    {
        var act = () => RevokeAllAsync(Guid.NewGuid());

        await act.Should().NotThrowAsync();
    }

    private async Task RevokeAllAsync(Guid userId)
    {
        await using var scope = _provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISessionRevoker>().RevokeAllAsync(userId);
    }

    private async Task<Guid> CreateUserAsync(string email)
    {
        await using var scope = _provider.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<IAccountService>()
            .CreateAsync(new NewAccount(email, "Player123", [Roles.User], EmailConfirmed: true, "Player"));

        return result.Value;
    }

    // One session as OpenIddict stores it: an ad-hoc authorization with a refresh token.
    private async Task CreateSessionAsync(Guid userId)
    {
        await using var scope = _provider.CreateAsyncScope();
        var authorizationManager = scope.ServiceProvider.GetRequiredService<IOpenIddictAuthorizationManager>();
        var tokenManager = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();

        var authorization = await authorizationManager.CreateAsync(new OpenIddictAuthorizationDescriptor
        {
            Subject = userId.ToString(),
            Status = Statuses.Valid,
            Type = AuthorizationTypes.AdHoc,
            CreationDate = DateTimeOffset.UtcNow
        });

        await tokenManager.CreateAsync(new OpenIddictTokenDescriptor
        {
            AuthorizationId = await authorizationManager.GetIdAsync(authorization),
            Subject = userId.ToString(),
            Status = Statuses.Valid,
            Type = TokenTypeIdentifiers.RefreshToken,
            CreationDate = DateTimeOffset.UtcNow,
            ExpirationDate = DateTimeOffset.UtcNow.AddDays(1)
        });
    }

    private async Task<IReadOnlyList<string?>> GetStatusesAsync(Guid userId)
    {
        await using var scope = _provider.CreateAsyncScope();
        var authorizationManager = scope.ServiceProvider.GetRequiredService<IOpenIddictAuthorizationManager>();
        var tokenManager = scope.ServiceProvider.GetRequiredService<IOpenIddictTokenManager>();
        var statuses = new List<string?>();

        await foreach (var authorization in authorizationManager.FindBySubjectAsync(userId.ToString()))
        {
            statuses.Add(await authorizationManager.GetStatusAsync(authorization));
        }

        await foreach (var token in tokenManager.FindBySubjectAsync(userId.ToString()))
        {
            statuses.Add(await tokenManager.GetStatusAsync(token));
        }

        return statuses;
    }

    private async Task<string?> GetSecurityStampAsync(Guid userId)
    {
        await using var scope = _provider.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = await userManager.FindByIdAsync(userId.ToString());

        return await userManager.GetSecurityStampAsync(user!);
    }
}
