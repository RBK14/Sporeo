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
using Sporeo.Identity.Core.EmailConfirmation.Commands.SendEmailConfirmation;
using Sporeo.Identity.Core.EmailConfirmation.Emails;

namespace Sporeo.Identity.Core.Tests.EmailConfirmation;

public sealed class SendEmailConfirmationCommandHandlerTests
{
    private const string Email = "player@sporeo.local";

    private readonly IEmailConfirmationService _emailConfirmationService = Substitute.For<IEmailConfirmationService>();
    private readonly IEmailSender _emailSender = Substitute.For<IEmailSender>();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly SendEmailConfirmationCommandHandler _sut;

    public SendEmailConfirmationCommandHandlerTests()
    {
        _sut = new SendEmailConfirmationCommandHandler(
            _emailConfirmationService,
            _emailSender,
            new FrontendLinks(new Uri("https://app.sporeo.app"), "reset-password", "confirm-email"));
    }

    [Fact]
    public async Task Handle_WhenTheAccountNeedsNoConfirmation_ShouldSucceedWithoutSending()
    {
        _emailConfirmationService.CreateTokenAsync(_userId, Arg.Any<CancellationToken>())
            .Returns((EmailLinkTicket?)null);

        var result = await _sut.Handle(new SendEmailConfirmationCommand(_userId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _emailSender.DidNotReceiveWithAnyArgs().SendAsync(default!, default);
    }

    [Fact]
    public async Task Handle_WhenTheAddressIsUnconfirmed_ShouldSendTheLinkToIt()
    {
        _emailConfirmationService.CreateTokenAsync(_userId, Arg.Any<CancellationToken>())
            .Returns(new EmailLinkTicket(_userId, Email, "abc-token", TimeSpan.FromDays(1)));
        EmailMessage? sent = null;
        await _emailSender.SendAsync(Arg.Do<EmailMessage>(message => sent = message), Arg.Any<CancellationToken>());

        var result = await _sut.Handle(new SendEmailConfirmationCommand(_userId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        sent.Should().NotBeNull();
        sent!.Kind.Should().Be(EmailConfirmationEmail.Kind);
        sent.To.Should().Be(new EmailRecipient(_userId, Email));
        sent.TextBody.Should().Contain($"https://app.sporeo.app/confirm-email?userId={_userId:D}&token=abc-token");
    }

    [Fact]
    public async Task Handle_WhenDeliveryFails_ShouldThrowSoTheConsumerRetries()
    {
        _emailConfirmationService.CreateTokenAsync(_userId, Arg.Any<CancellationToken>())
            .Returns(new EmailLinkTicket(_userId, Email, "abc-token", TimeSpan.FromDays(1)));
        _emailSender.SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new EmailDeliveryException(EmailConfirmationEmail.Kind, _userId));

        var act = () => _sut.Handle(new SendEmailConfirmationCommand(_userId), CancellationToken.None);

        await act.Should().ThrowAsync<EmailDeliveryException>();
    }
}
