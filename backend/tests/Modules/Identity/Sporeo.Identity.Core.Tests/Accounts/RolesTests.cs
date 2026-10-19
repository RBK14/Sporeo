using FluentAssertions;
using Sporeo.Identity.Core.Accounts;

namespace Sporeo.Identity.Core.Tests.Accounts;

public sealed class RolesTests
{
    [Fact]
    public void All_ShouldContainExactlyTheRolesUsedInTokens()
    {
        // Other services authorize by these names, so a rename must fail a test first.
        Roles.All.Should().Equal("Admin", "User");
    }
}
