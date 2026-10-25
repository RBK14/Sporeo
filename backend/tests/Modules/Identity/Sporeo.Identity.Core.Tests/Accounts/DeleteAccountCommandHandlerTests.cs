using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Accounts.Abstractions;
using Sporeo.Identity.Core.Accounts.Commands.DeleteAccount;
using Sporeo.Identity.Core.Accounts.Emails;
using Sporeo.Identity.Core.Accounts.Model;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Core.Email;
using Sporeo.Identity.Core.Email.Abstractions;
using Sporeo.Identity.Core.Email.Model;

namespace Sporeo.Identity.Core.Tests.Accounts;

public sealed class DeleteAccountCommandHandlerTests
{
    private const string Email = "player@sporeo.local";
    private const string Password = "Player123";

    private readonly IAccountDeletionService _deletionService = Substitute.For<IAccountDeletionService>();
    private readonly IEmailSender _emailSender = Substitute.For<IEmailSender>();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly DeleteAccountCommandHandler _sut;

    public DeleteAccountCommandHandlerTests()
    {
        _sut = new DeleteAccountCommandHandler(
            _deletionService,
            _emailSender,
            NullLogger<DeleteAccountCommandHandler>.Instance);
    }

    [Fact]
    public async Task Handle_WithIncorrectPassword_ShouldReturnTheErrorAndDeleteNothing()
    {
        GivenVerification(Result.Failure<AccountSummary?>(Errors.Account.IncorrectPassword));

        var result = await HandleAsync();

        result.Error.Should().Be(Errors.Account.IncorrectPassword);
        await _deletionService.DidNotReceiveWithAnyArgs().DeleteAsync(default, default);
        await _emailSender.DidNotReceiveWithAnyArgs().SendAsync(default!, default);
    }

    [Fact]
    public async Task Handle_WhenLockedOut_ShouldReturnTheErrorAndDeleteNothing()
    {
        GivenVerification(Result.Failure<AccountSummary?>(Errors.SignIn.LockedOut));

        var result = await HandleAsync();

        result.Error.Should().Be(Errors.SignIn.LockedOut);
        await _deletionService.DidNotReceiveWithAnyArgs().DeleteAsync(default, default);
    }

    [Fact]
    public async Task Handle_WhenTheAccountIsGoneAlready_ShouldSucceedWithoutDeletingOrSending()
    {
        GivenVerification(Result.Success<AccountSummary?>(null));

        var result = await HandleAsync();

        result.IsSuccess.Should().BeTrue();
        await _deletionService.DidNotReceiveWithAnyArgs().DeleteAsync(default, default);
        await _emailSender.DidNotReceiveWithAnyArgs().SendAsync(default!, default);
    }

    [Fact]
    public async Task Handle_ForTheLastAdministrator_ShouldReturnTheErrorWithoutTheNotice()
    {
        GivenVerification(Result.Success<AccountSummary?>(new AccountSummary(_userId, Email)));
        GivenDeletion(Result.Failure<bool>(Errors.Account.LastAdministrator));

        var result = await HandleAsync();

        result.Error.Should().Be(Errors.Account.LastAdministrator);
        await _emailSender.DidNotReceiveWithAnyArgs().SendAsync(default!, default);
    }

    [Fact]
    public async Task Handle_WhenAParallelRequestDeletedTheAccount_ShouldSucceedWithoutTheNotice()
    {
        GivenVerification(Result.Success<AccountSummary?>(new AccountSummary(_userId, Email)));
        GivenDeletion(Result.Success(false));

        var result = await HandleAsync();

        result.IsSuccess.Should().BeTrue();
        await _emailSender.DidNotReceiveWithAnyArgs().SendAsync(default!, default);
    }

    [Fact]
    public async Task Handle_WhenDeleted_ShouldSendTheNoticeToTheFormerAddress()
    {
        GivenVerification(Result.Success<AccountSummary?>(new AccountSummary(_userId, Email)));
        GivenDeletion(Result.Success(true));

        var result = await HandleAsync();

        result.IsSuccess.Should().BeTrue();
        await _deletionService.Received(1).DeleteAsync(_userId, Arg.Any<CancellationToken>());
        await _emailSender.Received(1).SendAsync(
            Arg.Is<EmailMessage>(message =>
                message.Kind == AccountDeletedEmail.Kind && message.To == new EmailRecipient(_userId, Email)),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenTheNoticeFails_ShouldStillSucceed()
    {
        GivenVerification(Result.Success<AccountSummary?>(new AccountSummary(_userId, Email)));
        GivenDeletion(Result.Success(true));
        _emailSender.SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new EmailDeliveryException(AccountDeletedEmail.Kind, _userId));

        var result = await HandleAsync();

        result.IsSuccess.Should().BeTrue();
    }

    private void GivenVerification(Result<AccountSummary?> result) =>
        _deletionService.VerifyPasswordAsync(_userId, Password, Arg.Any<CancellationToken>()).Returns(result);

    private void GivenDeletion(Result<bool> result) =>
        _deletionService.DeleteAsync(_userId, Arg.Any<CancellationToken>()).Returns(result);

    private Task<Result> HandleAsync() =>
        _sut.Handle(new DeleteAccountCommand(_userId, Password), CancellationToken.None);
}
