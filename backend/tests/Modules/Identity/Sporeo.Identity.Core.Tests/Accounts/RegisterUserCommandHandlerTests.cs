using FluentAssertions;
using NSubstitute;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Commands.RegisterUser;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Core.Common;

namespace Sporeo.Identity.Core.Tests.Accounts;

public sealed class RegisterUserCommandHandlerTests
{
    private readonly IAccountService _accountService = Substitute.For<IAccountService>();
    private readonly RegisterUserCommandHandler _sut;

    public RegisterUserCommandHandlerTests()
    {
        _sut = new RegisterUserCommandHandler(_accountService);
    }

    [Fact]
    public async Task Handle_ShouldCreateUnconfirmedAccountWithUserRoleOnly()
    {
        var userId = Guid.NewGuid();
        NewAccount? created = null;
        _accountService.CreateAsync(Arg.Do<NewAccount>(account => created = account), Arg.Any<CancellationToken>())
            .Returns(Result.Success(userId));

        var result = await _sut.Handle(
            new RegisterUserCommand(" player@sporeo.local ", "Player123", "  Player One  "),
            CancellationToken.None);

        result.Value.Should().Be(userId);
        created.Should().NotBeNull();
        created!.Email.Should().Be("player@sporeo.local");
        created.Password.Should().Be("Player123");
        created.Roles.Should().Equal(Roles.User);
        created.EmailConfirmed.Should().BeFalse();
        created.DisplayName.Should().Be("Player One");
    }

    [Fact]
    public async Task Handle_WhenEmailIsTaken_ShouldReturnTheError()
    {
        _accountService.CreateAsync(Arg.Any<NewAccount>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure<Guid>(Errors.Account.EmailTaken));

        var result = await _sut.Handle(
            new RegisterUserCommand("player@sporeo.local", "Player123", "Player"),
            CancellationToken.None);

        result.Error.Should().Be(Errors.Account.EmailTaken);
    }
}
