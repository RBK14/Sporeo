using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Core.Passwords.Abstractions;
using Sporeo.Identity.Core.Passwords.Model;
using Sporeo.Identity.Infrastructure.Accounts;
using Sporeo.Identity.Infrastructure.Persistence.Seeding;

namespace Sporeo.Identity.Infrastructure.Tests.Accounts;

public sealed class PasswordResetServiceTests : IAsyncLifetime
{
    private const string Email = "player@sporeo.local";
    private const string Password = "Player123";
    private const string NewPassword = "NewPlayer123";

    private ServiceProvider _provider = AccountsTestHost.Create(withAccountTokens: true);
    private Guid _userId;

    public Task InitializeAsync() => CreateAccountAsync(emailConfirmed: true);

    public async Task DisposeAsync() => await _provider.DisposeAsync();

    [Fact]
    public async Task CreateTokenAsync_ForExistingAccount_ShouldReturnAUrlSafeTokenWithItsLifespan()
    {
        var ticket = await CreateTokenAsync(Email);

        ticket.Should().NotBeNull();
        ticket!.UserId.Should().Be(_userId);
        ticket.Email.Should().Be(Email);
        ticket.Token.Should().MatchRegex("^[A-Za-z0-9_-]+$");
        ticket.ExpiresAfter.Should().Be(TimeSpan.FromHours(1));
    }

    [Fact]
    public async Task CreateTokenAsync_ForUnknownAddress_ShouldReturnNull()
    {
        (await CreateTokenAsync("nobody@sporeo.local")).Should().BeNull();
    }

    [Fact]
    public async Task CreateTokenAsync_WhenConfirmationIsRequiredAndTheAddressIsNot_ShouldReturnNull()
    {
        await _provider.DisposeAsync();
        _provider = AccountsTestHost.Create(withAccountTokens: true);
        await CreateAccountAsync(emailConfirmed: false);
        // The flag of the optional confirmation flow has no setting yet; UserManager reads this singleton.
        _provider.GetRequiredService<IOptions<IdentityOptions>>().Value.SignIn.RequireConfirmedEmail = true;

        (await CreateTokenAsync(Email)).Should().BeNull();
    }

    [Fact]
    public async Task ResetPasswordAsync_WithTheIssuedToken_ShouldSetTheNewPassword()
    {
        var ticket = await CreateTokenAsync(Email);

        var result = await ResetAsync(_userId, ticket!.Token, NewPassword);

        result.Value.Should().Be(new AccountSummary(_userId, Email));
        (await WithUserAsync((manager, user) => manager.CheckPasswordAsync(user, NewPassword))).Should().BeTrue();
        (await WithUserAsync((manager, user) => manager.CheckPasswordAsync(user, Password))).Should().BeFalse();
    }

    [Fact]
    public async Task ResetPasswordAsync_UsedTwice_ShouldRejectTheSecondUse()
    {
        var ticket = await CreateTokenAsync(Email);
        (await ResetAsync(_userId, ticket!.Token, NewPassword)).IsSuccess.Should().BeTrue();

        var again = await ResetAsync(_userId, ticket.Token, "Another123");

        again.Error.Should().Be(Errors.Account.InvalidResetToken);
    }

    [Theory]
    [InlineData("not base64url!")]
    [InlineData("YWJj")]
    public async Task ResetPasswordAsync_WithBadToken_ShouldReturnInvalidResetToken(string token)
    {
        (await ResetAsync(_userId, token, NewPassword)).Error.Should().Be(Errors.Account.InvalidResetToken);
    }

    [Fact]
    public async Task ResetPasswordAsync_ForUnknownAccount_ShouldReturnInvalidResetToken()
    {
        var ticket = await CreateTokenAsync(Email);

        (await ResetAsync(Guid.NewGuid(), ticket!.Token, NewPassword)).Error.Should().Be(Errors.Account.InvalidResetToken);
    }

    [Fact]
    public async Task ResetPasswordAsync_WithWeakPassword_ShouldReportTheRulesUnderNewPassword()
    {
        var ticket = await CreateTokenAsync(Email);

        var result = await ResetAsync(_userId, ticket!.Token, "weak");

        result.Error.Should().BeOfType<ValidationError>().Subject.Errors
            .Should().NotBeEmpty()
            .And.OnlyContain(error => error.PropertyName == PasswordResetService.NewPasswordField);
        (await WithUserAsync((manager, user) => manager.CheckPasswordAsync(user, Password))).Should().BeTrue();
    }

    [Fact]
    public async Task ResetPasswordAsync_ForLockedOutAccount_ShouldLiftTheLockout()
    {
        await WithUserAsync((manager, user) => manager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddMinutes(15)));
        await WithUserAsync((manager, user) => manager.AccessFailedAsync(user));
        var ticket = await CreateTokenAsync(Email);

        (await ResetAsync(_userId, ticket!.Token, NewPassword)).IsSuccess.Should().BeTrue();

        (await WithUserAsync((manager, user) => manager.IsLockedOutAsync(user))).Should().BeFalse();
        (await WithUserAsync((manager, user) => manager.GetAccessFailedCountAsync(user))).Should().Be(0);
    }

    [Fact]
    public async Task ResetPasswordAsync_ShouldChangeTheSecurityStamp()
    {
        var stamp = await WithUserAsync((manager, user) => manager.GetSecurityStampAsync(user));
        var ticket = await CreateTokenAsync(Email);

        await ResetAsync(_userId, ticket!.Token, NewPassword);

        (await WithUserAsync((manager, user) => manager.GetSecurityStampAsync(user))).Should().NotBe(stamp);
    }

    private async Task CreateAccountAsync(bool emailConfirmed)
    {
        await using var scope = _provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IdentityDatabaseSeeder>().SeedAsync();

        var created = await scope.ServiceProvider.GetRequiredService<IAccountService>()
            .CreateAsync(new NewAccount(Email, Password, [Roles.User], emailConfirmed, "Player"));
        _userId = created.Value;
    }

    private async Task<PasswordResetTicket?> CreateTokenAsync(string email)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IPasswordResetService>().CreateTokenAsync(email);
    }

    private async Task<Result<AccountSummary>> ResetAsync(Guid userId, string token, string newPassword)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IPasswordResetService>()
            .ResetPasswordAsync(userId, token, newPassword);
    }

    private async Task<T> WithUserAsync<T>(Func<UserManager<User>, User, Task<T>> action)
    {
        await using var scope = _provider.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = await userManager.FindByIdAsync(_userId.ToString());
        return await action(userManager, user!);
    }
}
