using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Sporeo.BuildingBlocks.Application.Messaging.EventBus;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Infrastructure.Accounts;
using Sporeo.Identity.Infrastructure.Persistence.Seeding;
using Sporeo.Identity.Messaging.Contracts.Events;

namespace Sporeo.Identity.Infrastructure.Tests.Accounts;

public sealed class AccountServiceTests : IAsyncLifetime
{
    private const string Email = "player@sporeo.local";
    private const string Password = "Player123";

    private readonly ServiceProvider _provider = AccountsTestHost.Create();

    public async Task InitializeAsync()
    {
        await using var scope = _provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IdentityDatabaseSeeder>().SeedAsync();
    }

    public async Task DisposeAsync() => await _provider.DisposeAsync();

    [Fact]
    public async Task CreateAsync_WithValidAccount_ShouldCreateItWithItsRoles()
    {
        var result = await CreateAsync(new NewAccount(Email, Password, [Roles.User], EmailConfirmed: false, "Player"));

        result.IsSuccess.Should().BeTrue();
        await using var scope = _provider.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = await userManager.FindByIdAsync(result.Value.ToString());
        user.Should().NotBeNull();
        user!.EmailConfirmed.Should().BeFalse();
        (await userManager.GetRolesAsync(user)).Should().BeEquivalentTo(Roles.User);
    }

    [Fact]
    public async Task CreateAsync_WithoutPassword_ShouldCreateAccountWithoutPassword()
    {
        var result = await CreateAsync(new NewAccount(Email, null, [Roles.User], EmailConfirmed: true, "Player"));

        result.IsSuccess.Should().BeTrue();
        await using var scope = _provider.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = await userManager.FindByIdAsync(result.Value.ToString());
        (await userManager.HasPasswordAsync(user!)).Should().BeFalse();
    }

    [Fact]
    public async Task CreateAsync_WhenEmailIsTakenWithDifferentCase_ShouldReturnEmailTaken()
    {
        await CreateAsync(new NewAccount(Email, Password, [Roles.User], EmailConfirmed: false, "Player"));

        var result = await CreateAsync(new NewAccount(Email.ToUpperInvariant(), Password, [Roles.User], EmailConfirmed: false, "Player"));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(Errors.Account.EmailTaken);
    }

    [Fact]
    public async Task CreateAsync_WithWeakPassword_ShouldReturnPasswordFieldErrors()
    {
        var result = await CreateAsync(new NewAccount(Email, "weak", [Roles.User], EmailConfirmed: false, "Player"));

        result.IsFailure.Should().BeTrue();
        var validationError = result.Error.Should().BeOfType<ValidationError>().Subject;
        validationError.Errors.Should().NotBeEmpty()
            .And.OnlyContain(error =>
                error.Code == Errors.Account.InvalidPasswordCode && error.PropertyName == "Password");
    }

    [Fact]
    public async Task CreateAsync_WithValidAccount_ShouldPublishRegistrationWithAccountIdAsMessageId()
    {
        var eventBus = _provider.GetRequiredService<IEventBus>();

        var result = await CreateAsync(new NewAccount(Email, Password, [Roles.User], EmailConfirmed: false, "Player"));

        await eventBus.Received(1).PublishAsync(
            Arg.Is<UserRegisteredIntegrationEvent>(registered =>
                registered.UserId == result.Value &&
                registered.Email == Email &&
                registered.DisplayName == "Player" &&
                registered.RegisteredAt != default),
            result.Value,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_WhenAccountIsRejected_ShouldNotPublish()
    {
        var eventBus = _provider.GetRequiredService<IEventBus>();

        await CreateAsync(new NewAccount(Email, "weak", [Roles.User], EmailConfirmed: false, "Player"));

        await eventBus.DidNotReceiveWithAnyArgs().PublishAsync<UserRegisteredIntegrationEvent>(default!, default, default);
    }

    [Fact]
    public async Task FindByEmailAsync_ShouldFindAccountRegardlessOfCase()
    {
        var created = await CreateAsync(new NewAccount(Email, Password, [Roles.User], EmailConfirmed: false, "Player"));

        await using var scope = _provider.CreateAsyncScope();
        var account = await scope.ServiceProvider.GetRequiredService<IAccountService>()
            .FindByEmailAsync(Email.ToUpperInvariant());

        account.Should().Be(new AccountSummary(created.Value, Email));
    }

    [Fact]
    public async Task FindByEmailAsync_WhenMissing_ShouldReturnNull()
    {
        await using var scope = _provider.CreateAsyncScope();
        var account = await scope.ServiceProvider.GetRequiredService<IAccountService>().FindByEmailAsync(Email);

        account.Should().BeNull();
    }

    private async Task<Result<Guid>> CreateAsync(NewAccount account)
    {
        await using var scope = _provider.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAccountService>().CreateAsync(account);
    }
}
