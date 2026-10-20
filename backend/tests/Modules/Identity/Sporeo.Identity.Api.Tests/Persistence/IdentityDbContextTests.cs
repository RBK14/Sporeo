using FluentAssertions;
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
    [InlineData(typeof(User), "AspNetUsers")]
    [InlineData(typeof(IdentityRole<Guid>), "AspNetRoles")]
    [InlineData(typeof(OpenIddictEntityFrameworkCoreApplication<Guid>), "OpenIddictApplications")]
    [InlineData(typeof(OpenIddictEntityFrameworkCoreAuthorization<Guid>), "OpenIddictAuthorizations")]
    [InlineData(typeof(OpenIddictEntityFrameworkCoreScope<Guid>), "OpenIddictScopes")]
    [InlineData(typeof(OpenIddictEntityFrameworkCoreToken<Guid>), "OpenIddictTokens")]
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
