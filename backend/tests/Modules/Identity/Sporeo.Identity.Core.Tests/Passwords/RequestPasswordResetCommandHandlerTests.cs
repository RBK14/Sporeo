using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Sporeo.Identity.Core.Email;
using Sporeo.Identity.Core.Email.Abstractions;
using Sporeo.Identity.Core.Email.Model;
using Sporeo.Identity.Core.Passwords.Abstractions;
using Sporeo.Identity.Core.Passwords.Commands.RequestPasswordReset;
using Sporeo.Identity.Core.Passwords.Emails;
using Sporeo.Identity.Core.Passwords.Model;

namespace Sporeo.Identity.Core.Tests.Passwords;

public sealed class RequestPasswordResetCommandHandlerTests
{
    private const string Email = "player@sporeo.local";

    private readonly IPasswordResetService _passwordResetService = Substitute.For<IPasswordResetService>();
    private readonly IEmailSender _emailSender = Substitute.For<IEmailSender>();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly RequestPasswordResetCommandHandler _sut;

    public RequestPasswordResetCommandHandlerTests()
    {
        _sut = new RequestPasswordResetCommandHandler(
            _passwordResetService,
            _emailSender,
            new FrontendLinks(new Uri("https://app.sporeo.app"), "reset-password", "confirm-email"),
            NullLogger<RequestPasswordResetCommandHandler>.Instance);
    }

    [Fact]
    public async Task Handle_WhenNoAccountUsesTheAddress_ShouldSucceedWithoutSending()
    {
        _passwordResetService.CreateTokenAsync(Email, Arg.Any<CancellationToken>()).Returns((PasswordResetTicket?)null);

        var result = await _sut.Handle(new RequestPasswordResetCommand(Email), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await _emailSender.DidNotReceiveWithAnyArgs().SendAsync(default!, default);
    }

    [Fact]
    public async Task Handle_WhenAccountExists_ShouldSendTheLinkToItsAddress()
    {
        _passwordResetService.CreateTokenAsync(Email, Arg.Any<CancellationToken>())
            .Returns(new PasswordResetTicket(_userId, Email, "abc-token", TimeSpan.FromHours(1)));
        EmailMessage? sent = null;
        await _emailSender.SendAsync(Arg.Do<EmailMessage>(message => sent = message), Arg.Any<CancellationToken>());

        var result = await _sut.Handle(new RequestPasswordResetCommand($"  {Email} "), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        sent.Should().NotBeNull();
        sent!.Kind.Should().Be(PasswordResetEmail.Kind);
        sent.To.Should().Be(new EmailRecipient(_userId, Email));
        sent.TextBody.Should().Contain($"https://app.sporeo.app/reset-password?userId={_userId:D}&token=abc-token");
    }

    [Fact]
    public async Task Handle_WhenDeliveryFails_ShouldStillSucceed()
    {
        // The answer must not differ from an address without an account.
        _passwordResetService.CreateTokenAsync(Email, Arg.Any<CancellationToken>())
            .Returns(new PasswordResetTicket(_userId, Email, "abc-token", TimeSpan.FromHours(1)));
        _emailSender.SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new EmailDeliveryException(PasswordResetEmail.Kind, _userId));

        var result = await _sut.Handle(new RequestPasswordResetCommand(Email), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }
}
