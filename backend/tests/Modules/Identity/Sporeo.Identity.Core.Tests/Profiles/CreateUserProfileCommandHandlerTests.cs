// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Profiles;
using Sporeo.Identity.Core.Profiles.Abstractions;
using Sporeo.Identity.Core.Profiles.Commands.CreateUserProfile;
using Sporeo.Identity.Core.Profiles.Model;

namespace Sporeo.Identity.Core.Tests.Profiles;

public sealed class CreateUserProfileCommandHandlerTests
{
    private static readonly DateTimeOffset RegisteredAt = new(2026, 10, 20, 12, 0, 0, TimeSpan.Zero);

    private readonly IUserProfileRepository _profileRepository = Substitute.For<IUserProfileRepository>();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly CreateUserProfileCommandHandler _sut;

    public CreateUserProfileCommandHandlerTests()
    {
        _sut = new CreateUserProfileCommandHandler(_profileRepository, NullLogger<CreateUserProfileCommandHandler>.Instance);
    }

    [Fact]
    public async Task Handle_ShouldCreateProfileFromTheCommand()
    {
        _profileRepository.TryCreateAsync(Arg.Any<UserProfile>(), Arg.Any<CancellationToken>()).Returns(true);

        var result = await HandleAsync("Player One");

        result.IsSuccess.Should().BeTrue();
        await _profileRepository.Received(1).TryCreateAsync(
            Arg.Is<UserProfile>(profile =>
                profile.UserId == _userId
                && profile.DisplayName == "Player One"
                && profile.CreatedAt == RegisteredAt
                && profile.UpdatedAt == RegisteredAt),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenProfileAlreadyExists_ShouldSucceed()
    {
        _profileRepository.TryCreateAsync(Arg.Any<UserProfile>(), Arg.Any<CancellationToken>()).Returns(false);

        var result = await HandleAsync("Player One");

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WhenRepositoryFails_ShouldThrow()
    {
        // A database failure has to reach the caller, so the message is retried instead of lost.
        _profileRepository.TryCreateAsync(Arg.Any<UserProfile>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new TimeoutException("The database did not answer."));

        var act = () => HandleAsync("Player One");

        await act.Should().ThrowAsync<TimeoutException>();
    }

    [Fact]
    public async Task Handle_WithTooLongDisplayName_ShouldCreateProfileWithShortenedName()
    {
        // Saving a name longer than the column would fail on every retry and leave the account without a profile.
        _profileRepository.TryCreateAsync(Arg.Any<UserProfile>(), Arg.Any<CancellationToken>()).Returns(true);

        var result = await HandleAsync(new string('a', UserProfileDisplayName.MaxLength + 10));

        result.IsSuccess.Should().BeTrue();
        await _profileRepository.Received(1).TryCreateAsync(
            Arg.Is<UserProfile>(profile => profile.DisplayName == new string('a', UserProfileDisplayName.MaxLength)),
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Handle_WithBlankDisplayName_ShouldCreateProfileWithFallbackName(string? displayName)
    {
        _profileRepository.TryCreateAsync(Arg.Any<UserProfile>(), Arg.Any<CancellationToken>()).Returns(true);

        var result = await HandleAsync(displayName);

        result.IsSuccess.Should().BeTrue();
        var expected = UserProfileDisplayName.FallbackPrefix + _userId.ToString("N")[..4];
        await _profileRepository.Received(1).TryCreateAsync(
            Arg.Is<UserProfile>(profile => profile.DisplayName == expected),
            Arg.Any<CancellationToken>());
    }

    private Task<Result> HandleAsync(string? displayName) =>
        _sut.Handle(new CreateUserProfileCommand(_userId, displayName, RegisteredAt), CancellationToken.None);
}
