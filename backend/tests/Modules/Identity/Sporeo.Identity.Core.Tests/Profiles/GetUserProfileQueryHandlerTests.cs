using FluentAssertions;
using NSubstitute;
using Sporeo.Identity.Core.Common;
using Sporeo.Identity.Core.Profiles.Abstractions;
using Sporeo.Identity.Core.Profiles.Model;
using Sporeo.Identity.Core.Profiles.Queries.GetUserProfile;

namespace Sporeo.Identity.Core.Tests.Profiles;

public sealed class GetUserProfileQueryHandlerTests
{
    private readonly IUserProfileStore _profileStore = Substitute.For<IUserProfileStore>();
    private readonly GetUserProfileQueryHandler _sut;

    public GetUserProfileQueryHandlerTests()
    {
        _sut = new GetUserProfileQueryHandler(_profileStore);
    }

    [Fact]
    public async Task Handle_WhenProfileExists_ShouldReturnIt()
    {
        var userId = Guid.NewGuid();
        var profile = new UserProfile
        {
            UserId = userId,
            DisplayName = "Player",
            CreatedAt = DateTimeOffset.UnixEpoch,
            UpdatedAt = DateTimeOffset.UnixEpoch
        };
        _profileStore.FindAsync(userId, Arg.Any<CancellationToken>()).Returns(profile);

        var result = await _sut.Handle(new GetUserProfileQuery(userId), CancellationToken.None);

        result.Value.Should().BeSameAs(profile);
    }

    [Fact]
    public async Task Handle_WhenProfileDoesNotExist_ShouldReturnNotFound()
    {
        _profileStore.FindAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((UserProfile?)null);

        var result = await _sut.Handle(new GetUserProfileQuery(Guid.NewGuid()), CancellationToken.None);

        result.Error.Should().Be(Errors.Profile.NotFound);
    }
}
