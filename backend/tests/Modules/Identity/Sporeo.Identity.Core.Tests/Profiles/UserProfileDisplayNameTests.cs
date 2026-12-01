// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using Sporeo.Identity.Core.Accounts;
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
        new string('a', UserProfileDisplayName.MaxLength + 10),
        new string('a', UserProfileDisplayName.MaxLength - 1) + "😀",
        new string('a', UserProfileDisplayName.MaxLength - 1) + " b"
    };

    // Sign-up validates the display name it hands to the profile, so both must accept the same names.
    // The profile keeps its own copy to move to a users service on its own; this test goes away with that move.
    [Fact]
    public void Limits_ShouldMatchTheSignUpRules()
    {
        UserProfileDisplayName.MinLength.Should().Be(AccountRules.DisplayNameMinLength);
        UserProfileDisplayName.MaxLength.Should().Be(AccountRules.DisplayNameMaxLength);
    }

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
        var displayName = new string('a', UserProfileDisplayName.MaxLength + 10);

        UserProfileDisplayName.Normalize(displayName, UserId)
            .Should().Be(new string('a', UserProfileDisplayName.MaxLength));
    }

    [Fact]
    public void Normalize_WhenTheCutSplitsASurrogatePair_ShouldDropTheWholeCharacter()
    {
        // The emoji takes the 50th and 51st UTF-16 units, so cutting at 50 would keep only its first half.
        var displayName = new string('a', UserProfileDisplayName.MaxLength - 1) + "😀";

        UserProfileDisplayName.Normalize(displayName, UserId)
            .Should().Be(new string('a', UserProfileDisplayName.MaxLength - 1));
    }

    [Fact]
    public void Normalize_WhenTheCutEndsWithSpace_ShouldTrimIt()
    {
        var displayName = new string('a', UserProfileDisplayName.MaxLength - 1) + " b";

        UserProfileDisplayName.Normalize(displayName, UserId)
            .Should().Be(new string('a', UserProfileDisplayName.MaxLength - 1));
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

        normalized.Length.Should().BeInRange(UserProfileDisplayName.MinLength, UserProfileDisplayName.MaxLength);
        normalized.Should().Be(normalized.Trim());
    }
}
