// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Sporeo.Identity.Core.Email;
using Sporeo.Identity.Core.Email.Abstractions;
using Sporeo.Identity.Core.Email.Model;
using Sporeo.Identity.Core.EmailConfirmation.Abstractions;
using Sporeo.Identity.Core.EmailConfirmation.Commands.ResendEmailConfirmation;
using Sporeo.Identity.Core.EmailConfirmation.Emails;

namespace Sporeo.Identity.Core.Tests.EmailConfirmation;

public sealed class ResendEmailConfirmationCommandHandlerTests
{
    private const string Email = "player@sporeo.local";

    private readonly IEmailConfirmationService _emailConfirmationService = Substitute.For<IEmailConfirmationService>();
    private readonly IEmailSender _emailSender = Substitute.For<IEmailSender>();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly ResendEmailConfirmationCommandHandler _sut;

    public ResendEmailConfirmationCommandHandlerTests()
    {
        _sut = new ResendEmailConfirmationCommandHandler(
            _emailConfirmationService,
            _emailSender,
            new FrontendLinks(new Uri("https://app.sporeo.app"), "reset-password", "confirm-email"));
    }

    [Fact]
    public async Task Handle_WhenNoUnconfirmedAccountUsesTheAddress_ShouldSucceedWithoutSending()
    {
        _emailConfirmationService.CreateTokenAsync(Email, Arg.Any<CancellationToken>())
            .Returns((EmailLinkTicket?)null);

        var result = await _sut.Handle(new ResendEmailConfirmationCommand(Email), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _emailSender.DidNotReceiveWithAnyArgs().SendAsync(default!, default);
    }

    [Fact]
    public async Task Handle_WhenDeliveryFails_ShouldStillSucceed()
    {
        // The answer must not differ from an address without an unconfirmed account.
        _emailConfirmationService.CreateTokenAsync(Email, Arg.Any<CancellationToken>())
            .Returns(new EmailLinkTicket(_userId, Email, "abc-token", TimeSpan.FromDays(1)));
        _emailSender.SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new EmailDeliveryException(EmailConfirmationEmail.Kind, _userId));

        var result = await _sut.Handle(new ResendEmailConfirmationCommand(Email), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }
}
