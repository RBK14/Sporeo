using FluentAssertions;
using NSubstitute;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Core.Administrators.Abstractions;
using Sporeo.Identity.Core.Administrators.Commands.GrantAdministrator;
using Sporeo.Identity.Core.Administrators.Commands.RevokeAdministrator;
using Sporeo.Identity.Core.Administrators.Model;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Core.Sessions.Abstractions;

namespace Sporeo.Identity.Core.Tests.Administrators;

public sealed class AdministratorRoleCommandHandlerTests
{
    private const string Email = "player@sporeo.local";

    private readonly IAccountService _accountService = Substitute.For<IAccountService>();
    private readonly IAdministratorRoleService _roleService = Substitute.For<IAdministratorRoleService>();
    private readonly ISessionRevoker _sessionRevoker = Substitute.For<ISessionRevoker>();
    private readonly Guid _userId = Guid.NewGuid();

    [Fact]
    public async Task Grant_WhenNoAccountUsesTheAddress_ShouldReturnNotFound()
    {
        var result = await Grant().Handle(new GrantAdministratorCommand(Email), CancellationToken.None);

        result.Error.Should().Be(Errors.Account.NotFound);
        await _roleService.DidNotReceiveWithAnyArgs().GrantAsync(default, default);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Grant_ShouldReportWhetherTheRoleChanged(bool changed)
    {
        GivenAccount();
        _roleService.GrantAsync(_userId, Arg.Any<CancellationToken>()).Returns(Result.Success(changed));

        var result = await Grant().Handle(new GrantAdministratorCommand($" {Email} "), CancellationToken.None);

        result.Value.Should().Be(new AdministratorChange(_userId, changed));
    }

    [Fact]
    public async Task Revoke_WhenNoAccountUsesTheAddress_ShouldReturnNotFound()
    {
        var result = await Revoke().Handle(new RevokeAdministratorCommand(Email), CancellationToken.None);

        result.Error.Should().Be(Errors.Account.NotFound);
        await _roleService.DidNotReceiveWithAnyArgs().RevokeAsync(default, default);
    }

    [Fact]
    public async Task Revoke_WhenTheRoleIsRevoked_ShouldEndEverySession()
    {
        GivenAccount();
        _roleService.RevokeAsync(_userId, Arg.Any<CancellationToken>()).Returns(Result.Success(true));

        var result = await Revoke().Handle(new RevokeAdministratorCommand(Email), CancellationToken.None);

        result.Value.Should().Be(new AdministratorChange(_userId, Changed: true));
        await _sessionRevoker.Received(1).RevokeAllAsync(_userId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Revoke_WhenTheAccountIsNoAdministrator_ShouldKeepTheSessions()
    {
        GivenAccount();
        _roleService.RevokeAsync(_userId, Arg.Any<CancellationToken>()).Returns(Result.Success(false));

        var result = await Revoke().Handle(new RevokeAdministratorCommand(Email), CancellationToken.None);

        result.Value.Should().Be(new AdministratorChange(_userId, Changed: false));
        await _sessionRevoker.DidNotReceiveWithAnyArgs().RevokeAllAsync(default, default);
    }

    [Fact]
    public async Task Revoke_OfTheLastAdministrator_ShouldFailAndKeepTheSessions()
    {
        GivenAccount();
        _roleService.RevokeAsync(_userId, Arg.Any<CancellationToken>())
            .Returns(Result.Failure<bool>(Errors.Account.LastAdministrator));

        var result = await Revoke().Handle(new RevokeAdministratorCommand(Email), CancellationToken.None);

        result.Error.Should().Be(Errors.Account.LastAdministrator);
        await _sessionRevoker.DidNotReceiveWithAnyArgs().RevokeAllAsync(default, default);
    }

    private void GivenAccount() =>
        _accountService.FindByEmailAsync(Email, Arg.Any<CancellationToken>()).Returns(new AccountSummary(_userId, Email));

    private GrantAdministratorCommandHandler Grant() => new(_accountService, _roleService);

    private RevokeAdministratorCommandHandler Revoke() => new(_accountService, _roleService, _sessionRevoker);
}
