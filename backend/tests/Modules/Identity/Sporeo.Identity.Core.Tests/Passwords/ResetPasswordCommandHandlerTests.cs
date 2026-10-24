using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Core.Email;
using Sporeo.Identity.Core.Email.Abstractions;
using Sporeo.Identity.Core.Email.Model;
using Sporeo.Identity.Core.Passwords.Abstractions;
using Sporeo.Identity.Core.Passwords.Commands.ResetPassword;
using Sporeo.Identity.Core.Passwords.Emails;
using Sporeo.Identity.Core.Sessions.Abstractions;

namespace Sporeo.Identity.Core.Tests.Passwords;

public sealed class ResetPasswordCommandHandlerTests
{
    private const string Email = "player@sporeo.local";
    private const string Token = "abc-token";
    private const string NewPassword = "NewPlayer123";

    private readonly IPasswordResetService _passwordResetService = Substitute.For<IPasswordResetService>();
    private readonly ISessionRevoker _sessionRevoker = Substitute.For<ISessionRevoker>();
    private readonly IEmailSender _emailSender = Substitute.For<IEmailSender>();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly ResetPasswordCommandHandler _sut;

    public ResetPasswordCommandHandlerTests()
    {
        _sut = new ResetPasswordCommandHandler(
            _passwordResetService,
            _sessionRevoker,
            _emailSender,
            NullLogger<ResetPasswordCommandHandler>.Instance);
    }

    [Fact]
    public async Task Handle_WhenTheResetFails_ShouldReturnTheErrorAndChangeNothingElse()
    {
        _passwordResetService.ResetPasswordAsync(_userId, Token, NewPassword, Arg.Any<CancellationToken>())
            .Returns(Result.Failure<AccountSummary>(Errors.Account.InvalidResetToken));

        var result = await HandleAsync();

        result.Error.Should().Be(Errors.Account.InvalidResetToken);
        await _sessionRevoker.DidNotReceiveWithAnyArgs().RevokeAllAsync(default, default);
        await _emailSender.DidNotReceiveWithAnyArgs().SendAsync(default!, default);
    }

    [Fact]
    public async Task Handle_WhenTheResetSucceeds_ShouldEndEverySessionAndSendTheNotice()
    {
        _passwordResetService.ResetPasswordAsync(_userId, Token, NewPassword, Arg.Any<CancellationToken>())
            .Returns(Result.Success(new AccountSummary(_userId, Email)));

        var result = await HandleAsync();

        result.IsSuccess.Should().BeTrue();
        await _sessionRevoker.Received(1).RevokeAllAsync(_userId, Arg.Any<CancellationToken>());
        await _emailSender.Received(1).SendAsync(
            Arg.Is<EmailMessage>(message =>
                message.Kind == PasswordChangedEmail.Kind && message.To == new EmailRecipient(_userId, Email)),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenTheNoticeFails_ShouldStillSucceed()
    {
        _passwordResetService.ResetPasswordAsync(_userId, Token, NewPassword, Arg.Any<CancellationToken>())
            .Returns(Result.Success(new AccountSummary(_userId, Email)));
        _emailSender.SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new EmailDeliveryException(PasswordChangedEmail.Kind, _userId));

        var result = await HandleAsync();

        result.IsSuccess.Should().BeTrue();
        await _sessionRevoker.Received(1).RevokeAllAsync(_userId, Arg.Any<CancellationToken>());
    }

    private Task<Result> HandleAsync() =>
        _sut.Handle(new ResetPasswordCommand(_userId, Token, NewPassword), CancellationToken.None);
}
