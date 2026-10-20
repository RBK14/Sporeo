using FluentAssertions;
using Sporeo.Identity.Core.Profiles;
using Sporeo.Identity.Core.Profiles.Commands.UpdateUserProfile;

namespace Sporeo.Identity.Core.Tests.Profiles;

public sealed class UpdateUserProfileCommandValidatorTests
{
    private readonly UpdateUserProfileCommandValidator _sut = new();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" a ")]
    public void Validate_WithTooShortDisplayName_ShouldFailOnDisplayName(string displayName)
    {
        var result = _sut.Validate(new UpdateUserProfileCommand(Guid.NewGuid(), displayName));

        result.Errors.Should().NotBeEmpty()
            .And.OnlyContain(error => error.PropertyName == nameof(UpdateUserProfileCommand.DisplayName));
    }

    [Fact]
    public void Validate_WithTooLongDisplayName_ShouldFailOnDisplayName()
    {
        var displayName = new string('a', UserProfileRules.DisplayNameMaxLength + 1);

        var result = _sut.Validate(new UpdateUserProfileCommand(Guid.NewGuid(), displayName));

        result.Errors.Should().ContainSingle()
            .Which.PropertyName.Should().Be(nameof(UpdateUserProfileCommand.DisplayName));
    }

    [Fact]
    public void Validate_WithLongestNameAfterTrimming_ShouldPass()
    {
        var displayName = $"  {new string('a', UserProfileRules.DisplayNameMaxLength)}  ";

        var result = _sut.Validate(new UpdateUserProfileCommand(Guid.NewGuid(), displayName));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithShortestName_ShouldPass()
    {
        var result = _sut.Validate(new UpdateUserProfileCommand(Guid.NewGuid(), "Al"));

        result.IsValid.Should().BeTrue();
    }
}
