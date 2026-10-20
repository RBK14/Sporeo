using FluentAssertions;
using NSubstitute;
using Sporeo.Identity.Core.Sessions.Abstractions;
using Sporeo.Identity.Core.Sessions.Commands.RevokeAllSessions;

namespace Sporeo.Identity.Core.Tests.Sessions;

public sealed class RevokeAllSessionsCommandHandlerTests
{
    [Fact]
    public async Task Handle_ShouldRevokeTheSessionsOfTheUser()
    {
        var userId = Guid.NewGuid();
        var sessionRevoker = Substitute.For<ISessionRevoker>();
        var sut = new RevokeAllSessionsCommandHandler(sessionRevoker);

        var result = await sut.Handle(new RevokeAllSessionsCommand(userId), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        await sessionRevoker.Received(1).RevokeAllAsync(userId, Arg.Any<CancellationToken>());
    }
}
