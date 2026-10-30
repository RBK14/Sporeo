using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.Identity.Core.Profiles.Model;
using Sporeo.Identity.Infrastructure.Profiles.Persistence;

namespace Sporeo.Identity.Api.Tests.Persistence;

public sealed class ProfileDbContextTests(IdentityApiFactory factory) : IClassFixture<IdentityApiFactory>
{
    [Fact]
    public void Model_ShouldMapProfilesToProfileSchemaWithoutRelations()
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ProfileDbContext>();

        var entity = dbContext.Model.FindEntityType(typeof(UserProfile));

        entity.Should().NotBeNull();
        entity!.GetSchema().Should().Be("profile");
        entity.GetTableName().Should().Be("user_profiles");
        entity.FindPrimaryKey()!.Properties.Should().ContainSingle()
            .Which.Name.Should().Be(nameof(UserProfile.UserId));
        // The profile knows the account only by its identifier, so it can move to a database of its own.
        entity.GetForeignKeys().Should().BeEmpty();
    }

    [Fact]
    public void MigrationsHistory_ShouldLiveInProfileSchema()
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ProfileDbContext>();

        var options = RelationalOptionsExtension.Extract(dbContext.GetService<IDbContextOptions>());

        options.MigrationsHistoryTableName.Should().Be("__EFMigrationsHistory");
        options.MigrationsHistoryTableSchema.Should().Be("profile");
    }
}
