using FluentAssertions;
using Sporeo.Identity.Core.Profiles;

namespace Sporeo.Identity.Core.Tests.Profiles;

public sealed class UserProfileDisplayNameTests
{
    private static readonly Guid UserId = Guid.Parse("a1b2c3d4-0000-0000-0000-000000000000");
    private const string FallbackName = "User-a1b2";

    public static TheoryData<string?> AnyNames => new()
    {
        null,
        "",
        "   ",
        "a",
        "Player One",
        "  Player One  ",
        new string('a', UserProfileRules.DisplayNameMaxLength + 10),
        new string('a', UserProfileRules.DisplayNameMaxLength - 1) + "😀",
        new string('a', UserProfileRules.DisplayNameMaxLength - 1) + " b"
    };

    [Fact]
    public void Normalize_WithValidName_ShouldReturnItUnchanged()
    {
        UserProfileDisplayName.Normalize("Player One", UserId).Should().Be("Player One");
    }

    [Fact]
    public void Normalize_ShouldTrimTheName()
    {
        UserProfileDisplayName.Normalize("  Player One  ", UserId).Should().Be("Player One");
    }

    [Fact]
    public void Normalize_WithTooLongName_ShouldShortenItToTheLongestAccepted()
    {
        var displayName = new string('a', UserProfileRules.DisplayNameMaxLength + 10);

        UserProfileDisplayName.Normalize(displayName, UserId)
            .Should().Be(new string('a', UserProfileRules.DisplayNameMaxLength));
    }

    [Fact]
    public void Normalize_WhenTheCutSplitsASurrogatePair_ShouldDropTheWholeCharacter()
    {
        // The emoji takes the 50th and 51st UTF-16 units, so cutting at 50 would keep only its first half.
        var displayName = new string('a', UserProfileRules.DisplayNameMaxLength - 1) + "😀";

        UserProfileDisplayName.Normalize(displayName, UserId)
            .Should().Be(new string('a', UserProfileRules.DisplayNameMaxLength - 1));
    }

    [Fact]
    public void Normalize_WhenTheCutEndsWithSpace_ShouldTrimIt()
    {
        var displayName = new string('a', UserProfileRules.DisplayNameMaxLength - 1) + " b";

        UserProfileDisplayName.Normalize(displayName, UserId)
            .Should().Be(new string('a', UserProfileRules.DisplayNameMaxLength - 1));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a")]
    [InlineData(" a ")]
    public void Normalize_WithMissingOrTooShortName_ShouldReturnTheFallbackName(string? displayName)
    {
        UserProfileDisplayName.Normalize(displayName, UserId).Should().Be(FallbackName);
    }

    [Theory]
    [MemberData(nameof(AnyNames))]
    public void Normalize_ShouldAlwaysSatisfyTheProfileRules(string? displayName)
    {
        var normalized = UserProfileDisplayName.Normalize(displayName, UserId);

        normalized.Length.Should().BeInRange(UserProfileRules.DisplayNameMinLength, UserProfileRules.DisplayNameMaxLength);
        normalized.Should().Be(normalized.Trim());
    }
}
