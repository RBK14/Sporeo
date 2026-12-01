// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Core.Administrators.Commands.CreateAdministrator;
using Sporeo.Identity.Core.Administrators.Emails;
using Sporeo.Identity.Core.Administrators.Model;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Core.Email;
using Sporeo.Identity.Core.Email.Abstractions;
using Sporeo.Identity.Core.Email.Model;
using Sporeo.Identity.Core.Passwords.Abstractions;

namespace Sporeo.Identity.Core.Tests.Administrators;

public sealed class CreateAdministratorCommandHandlerTests
{
    private const string Email = "admin@sporeo.app";

    private readonly IAccountService _accountService = Substitute.For<IAccountService>();
    private readonly IPasswordResetService _passwordResetService = Substitute.For<IPasswordResetService>();
    private readonly IEmailSender _emailSender = Substitute.For<IEmailSender>();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly CreateAdministratorCommandHandler _sut;

    public CreateAdministratorCommandHandlerTests()
    {
        _sut = new CreateAdministratorCommandHandler(
            _accountService,
            _passwordResetService,
            _emailSender,
            new FrontendLinks(new Uri("https://app.sporeo.app"), "reset-password", "confirm-email"));

        _passwordResetService.CreateTokenAsync(Email, Arg.Any<CancellationToken>())
            .Returns(new EmailLinkTicket(_userId, Email, "abc-token", TimeSpan.FromHours(1)));
    }

    [Fact]
    public async Task Handle_WhenTheAddressIsTaken_ShouldFailWithoutTokenOrEmail()
    {
        _accountService.CreateAsync(Arg.Any<NewAccount>(), Arg.Any<CancellationToken>())
            .Returns(Result.Failure<Guid>(Errors.Account.EmailTaken));

        var result = await _sut.Handle(new CreateAdministratorCommand(Email, "Ops"), CancellationToken.None);

        result.Error.Should().Be(Errors.Account.EmailTaken);
        await _passwordResetService.DidNotReceiveWithAnyArgs().CreateTokenAsync(default!, default);
        await _emailSender.DidNotReceiveWithAnyArgs().SendAsync(default!, default);
    }

    [Fact]
    public async Task Handle_WhenDeliveryFails_ShouldSucceedAndReportTheInvitationAsNotSent()
    {
        // The account exists already, so the result must not suggest that nothing changed.
        _accountService.CreateAsync(Arg.Any<NewAccount>(), Arg.Any<CancellationToken>()).Returns(Result.Success(_userId));
        _emailSender.SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new EmailDeliveryException(AdministratorInvitationEmail.Kind, _userId));

        var result = await _sut.Handle(new CreateAdministratorCommand(Email, "Ops"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(new CreatedAdministrator(_userId, InvitationSent: false));
    }
}
