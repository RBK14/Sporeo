using FluentAssertions;
using NSubstitute;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Core.EmailConfirmation.Abstractions;
using Sporeo.Identity.Core.EmailConfirmation.Commands.ConfirmEmail;

namespace Sporeo.Identity.Core.Tests.EmailConfirmation;

public sealed class ConfirmEmailCommandHandlerTests
{
    private readonly IEmailConfirmationService _emailConfirmationService = Substitute.For<IEmailConfirmationService>();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly ConfirmEmailCommandHandler _sut;

    public ConfirmEmailCommandHandlerTests()
    {
        _sut = new ConfirmEmailCommandHandler(_emailConfirmationService);
    }

    [Fact]
    public async Task Handle_WithValidToken_ShouldConfirm()
    {
        _emailConfirmationService.ConfirmAsync(_userId, "token", Arg.Any<CancellationToken>()).Returns(Result.Success());

        var result = await _sut.Handle(new ConfirmEmailCommand(_userId, "token"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WithInvalidToken_ShouldReturnTheError()
    {
        _emailConfirmationService.ConfirmAsync(_userId, "token", Arg.Any<CancellationToken>())
            .Returns(Result.Failure(Errors.Account.InvalidConfirmationToken));

        var result = await _sut.Handle(new ConfirmEmailCommand(_userId, "token"), CancellationToken.None);

        result.Error.Should().Be(Errors.Account.InvalidConfirmationToken);
    }
}
