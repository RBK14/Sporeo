using FluentAssertions;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Profiles;

namespace Sporeo.Identity.Core.Tests.Profiles;

public sealed class UserProfileRulesTests
{
    // Sign-up validates the display name it hands to the profile, so both must accept the same names.
    // The profile keeps its own copy to move to a users service on its own; this test goes away with that move.
    [Fact]
    public void DisplayNameLimits_ShouldMatchTheSignUpRules()
    {
        UserProfileRules.DisplayNameMinLength.Should().Be(AccountRules.DisplayNameMinLength);
        UserProfileRules.DisplayNameMaxLength.Should().Be(AccountRules.DisplayNameMaxLength);
    }
}
