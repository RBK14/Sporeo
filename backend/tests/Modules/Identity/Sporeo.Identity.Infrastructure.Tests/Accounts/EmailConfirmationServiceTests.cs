using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Core.EmailConfirmation.Abstractions;
using Sporeo.Identity.Core.EmailConfirmation.Model;
using Sporeo.Identity.Core.Passwords.Abstractions;
using Sporeo.Identity.Infrastructure.Accounts;
using Sporeo.Identity.Infrastructure.Configuration;
using Sporeo.Identity.Infrastructure.Persistence.Seeding;

namespace Sporeo.Identity.Infrastructure.Tests.Accounts;

public sealed class EmailConfirmationServiceTests : IAsyncLifetime
{
    private const string Email = "player@sporeo.local";

    private ServiceProvider _provider = AccountsTestHost.Create(withAccountTokens: true);
    private Guid _userId;

    public Task InitializeAsync() => CreateAccountAsync(emailConfirmed: false);

    public async Task DisposeAsync() => await _provider.DisposeAsync();

    [Fact]
    public async Task CreateTokenAsync_ForUnconfirmedAccount_ShouldReturnAUrlSafeTokenWithItsLifespan()
    {
        var ticket = await CreateTokenAsync(_userId);

        ticket.Should().NotBeNull();
        ticket!.UserId.Should().Be(_userId);
        ticket.Email.Should().Be(Email);
        ticket.Token.Should().MatchRegex("^[A-Za-z0-9_-]+$");
        ticket.ExpiresAfter.Should().Be(TimeSpan.FromDays(1));
    }

    [Fact]
    public async Task CreateTokenAsync_ByAddress_ShouldReturnTheSameAccount()
    {
        var ticket = await WithServiceAsync(service => service.CreateTokenAsync(Email));

        ticket!.UserId.Should().Be(_userId);
    }

    [Fact]
    public async Task CreateTokenAsync_ForUnknownAccount_ShouldReturnNull()
    {
        (await CreateTokenAsync(Guid.NewGuid())).Should().BeNull();
        (await WithServiceAsync(service => service.CreateTokenAsync("nobody@sporeo.local"))).Should().BeNull();
    }

    [Fact]
    public async Task CreateTokenAsync_ForConfirmedAccount_ShouldReturnNull()
    {
        await ReplaceAccountAsync(emailConfirmed: true);

        (await CreateTokenAsync(_userId)).Should().BeNull();
        (await WithServiceAsync(service => service.CreateTokenAsync(Email))).Should().BeNull();
    }

    [Fact]
    public async Task CreateTokenAsync_ShouldTakeTheLifespanFromTheOptions()
    {
        await _provider.DisposeAsync();
        _provider = AccountsTestHost.Create(
            new Dictionary<string, string?> { ["Identity:Accounts:EmailConfirmation:TokenLifespan"] = "2.00:00:00" },
            withAccountTokens: true);
        await CreateAccountAsync(emailConfirmed: false);

        (await CreateTokenAsync(_userId))!.ExpiresAfter.Should().Be(TimeSpan.FromDays(2));
    }

    [Fact]
    public async Task ConfirmAsync_WithTheIssuedToken_ShouldConfirmTheAddress()
    {
        var ticket = await CreateTokenAsync(_userId);

        var result = await ConfirmAsync(_userId, ticket!.Token);

        result.IsSuccess.Should().BeTrue();
        (await WithUserAsync((manager, user) => manager.IsEmailConfirmedAsync(user))).Should().BeTrue();
    }

    [Fact]
    public async Task ConfirmAsync_UsedTwice_ShouldSucceedAgain()
    {
        var ticket = await CreateTokenAsync(_userId);
        (await ConfirmAsync(_userId, ticket!.Token)).IsSuccess.Should().BeTrue();

        (await ConfirmAsync(_userId, ticket.Token)).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task ConfirmAsync_WithAPasswordResetToken_ShouldReturnInvalidConfirmationToken()
    {
        // The token providers protect with different purposes, so one kind of link never passes as the other.
        await using var scope = _provider.CreateAsyncScope();
        var resetTicket = await scope.ServiceProvider.GetRequiredService<IPasswordResetService>().CreateTokenAsync(Email);

        (await ConfirmAsync(_userId, resetTicket!.Token)).Error.Should().Be(Errors.Account.InvalidConfirmationToken);
        (await WithUserAsync((manager, user) => manager.IsEmailConfirmedAsync(user))).Should().BeFalse();
    }

    [Fact]
    public async Task ConfirmAsync_ForAnotherAccount_ShouldReturnInvalidConfirmationToken()
    {
        var ticket = await CreateTokenAsync(_userId);

        (await ConfirmAsync(Guid.NewGuid(), ticket!.Token)).Error.Should().Be(Errors.Account.InvalidConfirmationToken);
    }

    [Fact]
    public async Task ConfirmAsync_AfterTheSecurityStampChanged_ShouldReturnInvalidConfirmationToken()
    {
        var ticket = await CreateTokenAsync(_userId);
        await WithUserAsync((manager, user) => manager.UpdateSecurityStampAsync(user));

        (await ConfirmAsync(_userId, ticket!.Token)).Error.Should().Be(Errors.Account.InvalidConfirmationToken);
    }

    [Theory]
    [InlineData("not base64url!")]
    [InlineData("YWJj")]
    public async Task ConfirmAsync_WithBadToken_ShouldReturnInvalidConfirmationToken(string token)
    {
        (await ConfirmAsync(_userId, token)).Error.Should().Be(Errors.Account.InvalidConfirmationToken);
    }

    [Fact]
    public void Options_WhenRequired_ShouldRequireConfirmedAddressesForSignIn()
    {
        using var provider = AccountsTestHost.Create(AccountsTestHost.EmailConfirmationRequired());

        provider.GetRequiredService<IOptions<IdentityOptions>>().Value.SignIn.RequireConfirmedEmail.Should().BeTrue();
    }

    [Fact]
    public void Options_ByDefault_ShouldNotRequireConfirmedAddresses()
    {
        _provider.GetRequiredService<IOptions<IdentityOptions>>().Value.SignIn.RequireConfirmedEmail.Should().BeFalse();
    }

    [Theory]
    [InlineData("00:30:00")]
    [InlineData("8.00:00:00")]
    public void Options_WithLifespanOutOfRange_ShouldFailValidation(string lifespan)
    {
        using var provider = AccountsTestHost.Create(
            new Dictionary<string, string?> { ["Identity:Accounts:EmailConfirmation:TokenLifespan"] = lifespan });

        var act = () => provider.GetRequiredService<IOptions<EmailConfirmationOptions>>().Value;

        act.Should().Throw<OptionsValidationException>();
    }

    private async Task CreateAccountAsync(bool emailConfirmed)
    {
        await using var scope = _provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IdentityDatabaseSeeder>().SeedAsync();

        var created = await scope.ServiceProvider.GetRequiredService<IAccountService>()
            .CreateAsync(new NewAccount(Email, "Player123", [Roles.User], emailConfirmed, "Player"));
        _userId = created.Value;
    }

    private async Task ReplaceAccountAsync(bool emailConfirmed)
    {
        await _provider.DisposeAsync();
        _provider = AccountsTestHost.Create(withAccountTokens: true);
        await CreateAccountAsync(emailConfirmed);
    }

    private Task<EmailConfirmationTicket?> CreateTokenAsync(Guid userId) =>
        WithServiceAsync(service => service.CreateTokenAsync(userId));

    private Task<Result> ConfirmAsync(Guid userId, string token) =>
        WithServiceAsync(service => service.ConfirmAsync(userId, token));

    private async Task<T> WithServiceAsync<T>(Func<IEmailConfirmationService, Task<T>> action)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<IEmailConfirmationService>());
    }

    private async Task<T> WithUserAsync<T>(Func<UserManager<User>, User, Task<T>> action)
    {
        await using var scope = _provider.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = await userManager.FindByIdAsync(_userId.ToString());
        return await action(userManager, user!);
    }
}
