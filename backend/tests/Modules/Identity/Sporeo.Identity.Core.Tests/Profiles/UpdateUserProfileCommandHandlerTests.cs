// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using NSubstitute;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Core.Profiles.Abstractions;
using Sporeo.Identity.Core.Profiles.Commands.UpdateUserProfile;
using Sporeo.Identity.Core.Profiles.Model;

namespace Sporeo.Identity.Core.Tests.Profiles;

public sealed class UpdateUserProfileCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 10, 20, 12, 0, 0, TimeSpan.Zero);

    private readonly IUserProfileRepository _profileRepository = Substitute.For<IUserProfileRepository>();
    private readonly TimeProvider _timeProvider = Substitute.For<TimeProvider>();
    private readonly UpdateUserProfileCommandHandler _sut;

    public UpdateUserProfileCommandHandlerTests()
    {
        _timeProvider.GetUtcNow().Returns(Now);
        _sut = new UpdateUserProfileCommandHandler(_profileRepository, _timeProvider);
    }

    [Fact]
    public async Task Handle_ShouldStoreTrimmedNameWithCurrentTime()
    {
        var userId = Guid.NewGuid();
        var updated = new UserProfile
        {
            UserId = userId,
            DisplayName = "Player One",
            CreatedAt = Now.AddDays(-1),
            UpdatedAt = Now
        };
        _profileRepository.UpdateDisplayNameAsync(userId, "Player One", Now, Arg.Any<CancellationToken>()).Returns(updated);

        var result = await _sut.Handle(new UpdateUserProfileCommand(userId, "  Player One  "), CancellationToken.None);

        result.Value.Should().BeSameAs(updated);
    }

    [Fact]
    public async Task Handle_WhenProfileDoesNotExist_ShouldReturnNotFound()
    {
        _profileRepository.UpdateDisplayNameAsync(
                Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns((UserProfile?)null);

        var result = await _sut.Handle(new UpdateUserProfileCommand(Guid.NewGuid(), "Player"), CancellationToken.None);

        result.Error.Should().Be(Errors.Profile.NotFound);
    }
}
