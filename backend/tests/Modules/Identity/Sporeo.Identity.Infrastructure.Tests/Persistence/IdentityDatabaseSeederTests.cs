using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Infrastructure.Accounts;
using Sporeo.Identity.Infrastructure.Persistence.Seeding;

namespace Sporeo.Identity.Infrastructure.Tests.Persistence;

public sealed class IdentityDatabaseSeederTests
{
    [Fact]
    public async Task SeedAsync_WhenSeedDisabled_ShouldCreateRolesOnly()
    {
        await using var provider = AccountsTestHost.Create();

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
        await using var provider = AccountsTestHost.Create(AccountsTestHost.SeedEnabled());

        await SeedAsync(provider);

        await using var scope = provider.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var admin = await userManager.FindByEmailAsync(AccountsTestHost.AdminEmail);

        admin.Should().NotBeNull();
        admin!.EmailConfirmed.Should().BeTrue();
        admin.UserName.Should().Be(AccountsTestHost.AdminEmail);
        (await userManager.GetRolesAsync(admin)).Should().BeEquivalentTo(Roles.Admin, Roles.User);
        (await userManager.CheckPasswordAsync(admin, AccountsTestHost.AdminPassword)).Should().BeTrue();
    }

    [Fact]
    public async Task SeedAsync_RunTwice_ShouldNotDuplicateRolesOrAccounts()
    {
        await using var provider = AccountsTestHost.Create(AccountsTestHost.SeedEnabled());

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
        await using var provider = AccountsTestHost.Create(AccountsTestHost.SeedEnabled());
        await SeedAsync(provider);

        await using (var scope = provider.CreateAsyncScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var admin = (await userManager.FindByEmailAsync(AccountsTestHost.AdminEmail))!;
            await userManager.ChangePasswordAsync(admin, AccountsTestHost.AdminPassword, "Changed123!");
            await userManager.RemoveFromRoleAsync(admin, Roles.User);
        }

        await SeedAsync(provider);

        await using (var scope = provider.CreateAsyncScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
            var admin = (await userManager.FindByEmailAsync(AccountsTestHost.AdminEmail))!;

            (await userManager.CheckPasswordAsync(admin, "Changed123!")).Should().BeTrue();
            (await userManager.GetRolesAsync(admin)).Should().BeEquivalentTo(Roles.Admin);
        }
    }

    [Fact]
    public async Task SeedAsync_WhenSeedEnabledOutsideDevelopment_ShouldThrowBeforeCreatingTheAdmin()
    {
        await using var provider = AccountsTestHost.Create(AccountsTestHost.SeedEnabled(), "Production");

        var act = () => SeedAsync(provider);

        await act.Should().ThrowAsync<OptionsValidationException>();
        await using var scope = provider.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<UserManager<User>>().Users.Should().BeEmpty();
    }

    [Fact]
    public async Task SeedAsync_WhenAdminPasswordBreaksTheRules_ShouldThrowWithoutTheCredentials()
    {
        await using var provider = AccountsTestHost.Create(AccountsTestHost.SeedEnabled(password: "weak"));

        var act = () => SeedAsync(provider);

        var exception = (await act.Should().ThrowAsync<InvalidOperationException>()).Which;
        exception.Message.Should().NotContain(AccountsTestHost.AdminEmail).And.NotContain("weak");
    }

    private static async Task SeedAsync(IServiceProvider provider)
    {
        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IdentityDatabaseSeeder>().SeedAsync();
    }
}
