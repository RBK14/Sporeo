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

public sealed class AccountSignInServiceTests : IAsyncLifetime
{
    private const string Email = "player@sporeo.local";
    private const string Password = "Player123";
    private const string WrongPassword = "Wrong1234";
    private const int MaxFailedAttempts = 5;

    private readonly ServiceProvider _provider = AccountsTestHost.Create();
    private Guid _userId;

    public async Task InitializeAsync()
    {
        await using var scope = _provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IdentityDatabaseSeeder>().SeedAsync();

        var created = await scope.ServiceProvider.GetRequiredService<IAccountService>()
            .CreateAsync(new NewAccount(Email, Password, [Roles.Admin, Roles.User], EmailConfirmed: true, "Player"));
        _userId = created.Value;
    }

    public async Task DisposeAsync() => await _provider.DisposeAsync();

    [Fact]
    public async Task CheckPasswordAsync_WithCorrectPassword_ShouldReturnAccountWithRolesAndStamp()
    {
        var result = await CheckPasswordAsync(Password);

        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().Be(_userId);
        result.Value.Email.Should().Be(Email);
        result.Value.Roles.Should().BeEquivalentTo([Roles.Admin, Roles.User]);
        result.Value.SecurityStamp.Should().Be(await WithUserAsync((manager, user) => manager.GetSecurityStampAsync(user)));
    }

    [Fact]
    public async Task CheckPasswordAsync_WithWrongPassword_ShouldReturnInvalidCredentialsAndCountTheAttempt()
    {
        var result = await CheckPasswordAsync(WrongPassword);

        result.Error.Should().Be(Errors.SignIn.InvalidCredentials);
        (await WithUserAsync((manager, user) => manager.GetAccessFailedCountAsync(user))).Should().Be(1);
    }

    [Fact]
    public async Task CheckPasswordAsync_WithUnknownEmail_ShouldReturnInvalidCredentials()
    {
        await using var scope = _provider.CreateAsyncScope();
        var sut = scope.ServiceProvider.GetRequiredService<IAccountSignInService>();

        var result = await sut.CheckPasswordAsync("nobody@sporeo.local", Password);

        result.Error.Should().Be(Errors.SignIn.InvalidCredentials);
    }

    [Fact]
    public async Task CheckPasswordAsync_AfterMaxFailedAttempts_ShouldLockOutEvenWithCorrectPassword()
    {
        for (var attempt = 1; attempt < MaxFailedAttempts; attempt++)
        {
            (await CheckPasswordAsync(WrongPassword)).Error.Should().Be(Errors.SignIn.InvalidCredentials);
        }

        (await CheckPasswordAsync(WrongPassword)).Error.Should().Be(Errors.SignIn.LockedOut);
        (await CheckPasswordAsync(Password)).Error.Should().Be(Errors.SignIn.LockedOut);
    }

    [Fact]
    public async Task CheckPasswordAsync_WithCorrectPassword_ShouldResetFailedAttempts()
    {
        await CheckPasswordAsync(WrongPassword);

        (await CheckPasswordAsync(Password)).IsSuccess.Should().BeTrue();

        (await WithUserAsync((manager, user) => manager.GetAccessFailedCountAsync(user))).Should().Be(0);
    }

    [Fact]
    public async Task GetActiveAccountAsync_WithCurrentStamp_ShouldReturnCurrentRoles()
    {
        var stamp = (await CheckPasswordAsync(Password)).Value.SecurityStamp;
        await WithUserAsync((manager, user) => manager.RemoveFromRoleAsync(user, Roles.Admin));

        var result = await GetActiveAccountAsync(_userId, stamp);

        result.IsSuccess.Should().BeTrue();
        result.Value.Roles.Should().BeEquivalentTo([Roles.User]);
    }

    [Fact]
    public async Task GetActiveAccountAsync_AfterStampChange_ShouldReturnSessionExpired()
    {
        var stamp = (await CheckPasswordAsync(Password)).Value.SecurityStamp;
        await WithUserAsync((manager, user) => manager.UpdateSecurityStampAsync(user));

        (await GetActiveAccountAsync(_userId, stamp)).Error.Should().Be(Errors.SignIn.SessionExpired);
    }

    [Fact]
    public async Task GetActiveAccountAsync_WhenLockedOut_ShouldStillReturnAccount()
    {
        var stamp = (await CheckPasswordAsync(Password)).Value.SecurityStamp;
        await WithUserAsync((manager, user) => manager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddMinutes(5)));

        var result = await GetActiveAccountAsync(_userId, stamp);

        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().Be(_userId);
    }

    [Fact]
    public async Task GetActiveAccountAsync_WhenAccountIsGone_ShouldReturnSessionExpired()
    {
        var stamp = (await CheckPasswordAsync(Password)).Value.SecurityStamp;
        await WithUserAsync((manager, user) => manager.DeleteAsync(user));

        (await GetActiveAccountAsync(_userId, stamp)).Error.Should().Be(Errors.SignIn.SessionExpired);
    }

    private async Task<Result<SignedInAccount>> CheckPasswordAsync(string password)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAccountSignInService>().CheckPasswordAsync(Email, password);
    }

    private async Task<Result<SignedInAccount>> GetActiveAccountAsync(Guid userId, string stamp)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAccountSignInService>().GetActiveAccountAsync(userId, stamp);
    }

    private async Task<T> WithUserAsync<T>(Func<UserManager<User>, User, Task<T>> action)
    {
        await using var scope = _provider.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = await userManager.FindByIdAsync(_userId.ToString());
        return await action(userManager, user!);
    }
}
