// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using NSubstitute;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Core.Sessions;
using Sporeo.Identity.Core.Sessions.Abstractions;
using Sporeo.Identity.Core.Sessions.Commands.RefreshSignIn;
using Sporeo.Identity.Core.Sessions.Commands.SignInWithPassword;
using Sporeo.Identity.Core.Sessions.Model;

namespace Sporeo.Identity.Core.Tests.Sessions;

public sealed class SignInCommandHandlerTests
{
    private const string Email = "admin@sporeo.local";
    private const string Password = "Admin123!";
    private const string Stamp = "stamp-1";

    private static readonly SignedInAccount Admin =
        new(Guid.NewGuid(), Email, [Roles.Admin, Roles.User], Stamp);

    private readonly IAccountSignInService _signInService = Substitute.For<IAccountSignInService>();

    [Fact]
    public async Task SignInWithPassword_FromWeb_ShouldReturnAccountWithAllRoles()
    {
        _signInService.CheckPasswordAsync(Email, Password, Arg.Any<CancellationToken>()).Returns(Admin);
        var sut = new SignInWithPasswordCommandHandler(_signInService);

        var result = await sut.Handle(new SignInWithPasswordCommand(Email, Password, SignInClients.Web), CancellationToken.None);

        result.Value.Should().BeEquivalentTo(Admin);
    }

    [Fact]
    public async Task SignInWithPassword_FromMobile_ShouldDropAdminRole()
    {
        _signInService.CheckPasswordAsync(Email, Password, Arg.Any<CancellationToken>()).Returns(Admin);
        var sut = new SignInWithPasswordCommandHandler(_signInService);

        var result = await sut.Handle(new SignInWithPasswordCommand(Email, Password, SignInClients.Mobile), CancellationToken.None);

        result.Value.Id.Should().Be(Admin.Id);
        result.Value.Roles.Should().BeEquivalentTo([Roles.User]);
    }

    [Theory]
    [MemberData(nameof(SignInErrors))]
    public async Task SignInWithPassword_WhenCheckFails_ShouldReturnItsError(Error error)
    {
        _signInService.CheckPasswordAsync(Email, Password, Arg.Any<CancellationToken>())
            .Returns(Result.Failure<SignedInAccount>(error));
        var sut = new SignInWithPasswordCommandHandler(_signInService);

        var result = await sut.Handle(new SignInWithPasswordCommand(Email, Password, SignInClients.Web), CancellationToken.None);

        result.Error.Should().Be(error);
    }

    [Fact]
    public void SignInWithPassword_ToString_ShouldNotContainCredentials()
    {
        var text = new SignInWithPasswordCommand(Email, Password, SignInClients.Web).ToString();

        text.Should().NotContain(Email).And.NotContain(Password);
    }

    [Fact]
    public async Task RefreshSignIn_ShouldReturnCurrentAccountWithRolesForClient()
    {
        _signInService.GetActiveAccountAsync(Admin.Id, Stamp, Arg.Any<CancellationToken>()).Returns(Admin);
        var sut = new RefreshSignInCommandHandler(_signInService);

        var fromWeb = await sut.Handle(new RefreshSignInCommand(Admin.Id, Stamp, SignInClients.Web), CancellationToken.None);
        var fromMobile = await sut.Handle(new RefreshSignInCommand(Admin.Id, Stamp, SignInClients.Mobile), CancellationToken.None);

        fromWeb.Value.Roles.Should().BeEquivalentTo([Roles.Admin, Roles.User]);
        fromMobile.Value.Roles.Should().BeEquivalentTo([Roles.User]);
    }

    [Fact]
    public async Task RefreshSignIn_WhenSessionExpired_ShouldReturnSessionExpired()
    {
        _signInService.GetActiveAccountAsync(Admin.Id, Stamp, Arg.Any<CancellationToken>())
            .Returns(Result.Failure<SignedInAccount>(Errors.SignIn.SessionExpired));
        var sut = new RefreshSignInCommandHandler(_signInService);

        var result = await sut.Handle(new RefreshSignInCommand(Admin.Id, Stamp, SignInClients.Web), CancellationToken.None);

        result.Error.Should().Be(Errors.SignIn.SessionExpired);
    }

    public static TheoryData<Error> SignInErrors() =>
    [
        Errors.SignIn.InvalidCredentials,
        Errors.SignIn.LockedOut,
        Errors.SignIn.EmailNotConfirmed
    ];
}
