// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using MassTransit.EntityFrameworkCoreIntegration;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using OpenIddict.EntityFrameworkCore.Models;
using Sporeo.Identity.Infrastructure.Accounts;
using Sporeo.Identity.Infrastructure.Persistence;

namespace Sporeo.Identity.Api.Tests.Persistence;

public sealed class IdentityDbContextTests(IdentityApiFactory factory) : IClassFixture<IdentityApiFactory>
{
    [Fact]
    public void Model_ShouldUseIdentitySchema()
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        dbContext.Model.GetDefaultSchema().Should().Be("identity");
    }

    [Fact]
    public void MigrationsHistory_ShouldLiveInIdentitySchema()
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        var options = RelationalOptionsExtension.Extract(dbContext.GetService<IDbContextOptions>());

        options.MigrationsHistoryTableName.Should().Be("__EFMigrationsHistory");
        options.MigrationsHistoryTableSchema.Should().Be("identity");
    }

    [Theory]
    [InlineData(typeof(OpenIddictEntityFrameworkCoreAuthorization<Guid>))]
    [InlineData(typeof(OpenIddictEntityFrameworkCoreToken<Guid>))]
    public void OpenIddictEntities_ShouldBeIndexedBySubject(Type entityType)
    {
        // Sessions are revoked and deleted by subject alone; the OpenIddict index puts ApplicationId first.
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        var entity = dbContext.Model.FindEntityType(entityType);

        entity!.GetIndexes().Should().Contain(index =>
            index.Properties.Count == 1 && index.Properties[0].Name == "Subject");
    }

    [Theory]
    [InlineData(typeof(OutboxMessage), "outbox_message")]
    [InlineData(typeof(OutboxState), "outbox_state")]
    [InlineData(typeof(InboxState), "inbox_state")]
    public void MassTransitEntities_ShouldMapToIdentitySchema(Type entityType, string tableName)
    {
        // The registration event is saved in the same transaction as the account, so the outbox lives beside it.
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        var entity = dbContext.Model.FindEntityType(entityType);

        entity.Should().NotBeNull();
        entity!.GetSchema().Should().Be("identity");
        entity.GetTableName().Should().Be(tableName);
    }

    [Theory]
    [InlineData(typeof(User), "asp_net_users")]
    [InlineData(typeof(IdentityRole<Guid>), "asp_net_roles")]
    [InlineData(typeof(OpenIddictEntityFrameworkCoreApplication<Guid>), "open_iddict_applications")]
    [InlineData(typeof(OpenIddictEntityFrameworkCoreAuthorization<Guid>), "open_iddict_authorizations")]
    [InlineData(typeof(OpenIddictEntityFrameworkCoreScope<Guid>), "open_iddict_scopes")]
    [InlineData(typeof(OpenIddictEntityFrameworkCoreToken<Guid>), "open_iddict_tokens")]
    public void Entities_ShouldMapToIdentitySchemaWithGuidKeys(Type entityType, string tableName)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        var entity = dbContext.Model.FindEntityType(entityType);

        entity.Should().NotBeNull();
        entity!.GetSchema().Should().Be("identity");
        entity.GetTableName().Should().Be(tableName);
        entity.FindPrimaryKey()!.Properties.Should().ContainSingle()
            .Which.ClrType.Should().Be<Guid>();
    }
}
