// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using OpenIddict.Abstractions;
using Sporeo.Identity.Api.Tests.Infrastructure;
using Sporeo.Identity.Core.Sessions;
using Sporeo.Identity.Infrastructure.Persistence.Seeding;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Sporeo.Identity.Api.Tests.Persistence;

[Collection(IdentityPostgresCollection.Name)]
public sealed class TokenClientSeederTests(IdentityTokenApiFactory factory)
{
    [Theory]
    [InlineData(SignInClients.Web)]
    [InlineData(SignInClients.Mobile)]
    public async Task Seed_ShouldRegisterPublicClientWithTokenPermissions(string clientId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var manager = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();

        var application = await manager.FindByClientIdAsync(clientId);

        application.Should().NotBeNull();
        (await manager.GetClientTypeAsync(application!)).Should().Be(ClientTypes.Public);
        (await manager.GetPermissionsAsync(application!)).Should().BeEquivalentTo(
        [
            Permissions.Endpoints.Token,
            Permissions.Endpoints.Revocation,
            Permissions.GrantTypes.Password,
            Permissions.GrantTypes.RefreshToken
        ]);
    }

    // The seed runs in the migrator alone, so the test resolves it there.
    [Fact]
    public async Task Seed_ShouldUpdateExistingClientInsteadOfDuplicatingIt()
    {
        await using var migrator = factory.CreateMigratorServices();
        await using var scope = migrator.CreateAsyncScope();
        var manager = scope.ServiceProvider.GetRequiredService<IOpenIddictApplicationManager>();
        var application = await manager.FindByClientIdAsync(SignInClients.Mobile);
        var descriptor = new OpenIddictApplicationDescriptor();
        await manager.PopulateAsync(descriptor, application!);
        descriptor.Permissions.Remove(Permissions.GrantTypes.RefreshToken);
        // A database seeded before the revocation endpoint existed.
        descriptor.Permissions.Remove(Permissions.Endpoints.Revocation);
        await manager.UpdateAsync(application!, descriptor);

        await scope.ServiceProvider.GetRequiredService<TokenClientSeeder>().SeedAsync();

        var seeded = await manager.FindByClientIdAsync(SignInClients.Mobile);
        (await manager.GetIdAsync(seeded!)).Should().Be(await manager.GetIdAsync(application!));
        (await manager.HasPermissionAsync(seeded!, Permissions.GrantTypes.RefreshToken)).Should().BeTrue();
        (await manager.HasPermissionAsync(seeded!, Permissions.Endpoints.Revocation)).Should().BeTrue();
        (await manager.CountAsync()).Should().Be(SignInClients.All.Count);
    }
}
