using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Core.Sessions.Abstractions;
using Sporeo.Identity.Core.Sessions.Model;
using Sporeo.Identity.Infrastructure.Accounts;
using Sporeo.Identity.Infrastructure.Persistence.Seeding;

namespace Sporeo.Identity.Infrastructure.Tests.Accounts;

/// <summary>
/// Sign-in while confirmed addresses are required (<c>Identity:Accounts:EmailConfirmation:Required</c>).
/// </summary>
public sealed class AccountSignInServiceEmailConfirmationTests : IAsyncLifetime
{
    private const string Email = "player@sporeo.local";
    private const string Password = "Player123";

    private readonly ServiceProvider _provider = AccountsTestHost.Create(AccountsTestHost.EmailConfirmationRequired());
    private Guid _userId;

    public async Task InitializeAsync()
    {
        await using var scope = _provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IdentityDatabaseSeeder>().SeedAsync();

        var created = await scope.ServiceProvider.GetRequiredService<IAccountService>()
            .CreateAsync(new NewAccount(Email, Password, [Roles.User], EmailConfirmed: false, "Player"));
        _userId = created.Value;
    }

    public async Task DisposeAsync() => await _provider.DisposeAsync();

    [Fact]
    public async Task CheckPasswordAsync_ForUnconfirmedAccountWithCorrectPassword_ShouldReturnEmailNotConfirmed()
    {
        (await CheckPasswordAsync(Password)).Error.Should().Be(Errors.SignIn.EmailNotConfirmed);
    }

    [Fact]
    public async Task CheckPasswordAsync_ForUnconfirmedAccountWithWrongPassword_ShouldAnswerLikeAnyAccountAndCountTheAttempt()
    {
        // Without the password nobody may learn that the address has an unconfirmed account.
        var result = await CheckPasswordAsync("Wrong1234");

        result.Error.Should().Be(Errors.SignIn.InvalidCredentials);
        (await WithUserAsync((manager, user) => manager.GetAccessFailedCountAsync(user))).Should().Be(1);
    }

    [Fact]
    public async Task CheckPasswordAsync_AfterConfirmation_ShouldSignIn()
    {
        await WithUserAsync(async (manager, user) =>
        {
            user.EmailConfirmed = true;
            return await manager.UpdateAsync(user);
        });

        (await CheckPasswordAsync(Password)).Value.Id.Should().Be(_userId);
    }

    [Fact]
    public async Task GetActiveAccountAsync_ForUnconfirmedAccount_ShouldReturnEmailNotConfirmed()
    {
        // A session that began before confirmed addresses were required: its stamp is still current.
        var stamp = await WithUserAsync((manager, user) => manager.GetSecurityStampAsync(user));

        (await GetActiveAccountAsync(stamp)).Error.Should().Be(Errors.SignIn.EmailNotConfirmed);
    }

    [Fact]
    public async Task GetActiveAccountAsync_AfterConfirmation_ShouldReturnTheAccount()
    {
        await WithUserAsync(async (manager, user) =>
        {
            user.EmailConfirmed = true;
            return await manager.UpdateAsync(user);
        });
        var stamp = await WithUserAsync((manager, user) => manager.GetSecurityStampAsync(user));

        (await GetActiveAccountAsync(stamp)).Value.Id.Should().Be(_userId);
    }

    private async Task<Result<SignedInAccount>> GetActiveAccountAsync(string stamp)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAccountSignInService>().GetActiveAccountAsync(_userId, stamp);
    }

    private async Task<Result<SignedInAccount>> CheckPasswordAsync(string password)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAccountSignInService>().CheckPasswordAsync(Email, password);
    }

    private async Task<T> WithUserAsync<T>(Func<UserManager<User>, User, Task<T>> action)
    {
        await using var scope = _provider.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = await userManager.FindByIdAsync(_userId.ToString());
        return await action(userManager, user!);
    }
}
