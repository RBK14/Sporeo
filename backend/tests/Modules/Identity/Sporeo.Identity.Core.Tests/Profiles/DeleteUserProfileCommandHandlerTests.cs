// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Sporeo.BuildingBlocks.Domain.Results;
using Sporeo.Identity.Core.Profiles.Abstractions;
using Sporeo.Identity.Core.Profiles.Commands.DeleteUserProfile;

namespace Sporeo.Identity.Core.Tests.Profiles;

public sealed class DeleteUserProfileCommandHandlerTests
{
    private readonly IUserProfileRepository _profileRepository = Substitute.For<IUserProfileRepository>();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly DeleteUserProfileCommandHandler _sut;

    public DeleteUserProfileCommandHandlerTests()
    {
        _sut = new DeleteUserProfileCommandHandler(_profileRepository, NullLogger<DeleteUserProfileCommandHandler>.Instance);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Handle_WhetherOrNotTheProfileExists_ShouldDeleteItAndSucceed(bool existed)
    {
        _profileRepository.DeleteAsync(_userId, Arg.Any<CancellationToken>()).Returns(existed);

        var result = await HandleAsync();

        result.IsSuccess.Should().BeTrue();
        await _profileRepository.Received(1).DeleteAsync(_userId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenRepositoryFails_ShouldThrow()
    {
        // A database failure has to reach the caller, so the message is retried instead of lost.
        _profileRepository.DeleteAsync(_userId, Arg.Any<CancellationToken>())
            .ThrowsAsync(new TimeoutException("The database did not answer."));

        var act = () => HandleAsync();

        await act.Should().ThrowAsync<TimeoutException>();
    }

    private Task<Result> HandleAsync() =>
        _sut.Handle(new DeleteUserProfileCommand(_userId), CancellationToken.None);
}
