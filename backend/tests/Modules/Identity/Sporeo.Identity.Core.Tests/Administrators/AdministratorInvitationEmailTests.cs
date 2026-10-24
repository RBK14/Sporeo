using FluentAssertions;
using Sporeo.Identity.Core.Administrators.Emails;
using Sporeo.Identity.Core.Email.Model;

namespace Sporeo.Identity.Core.Tests.Administrators;

public sealed class AdministratorInvitationEmailTests
{
    private static readonly EmailRecipient Recipient = new(Guid.NewGuid(), "admin@sporeo.app");
    private static readonly Uri Link = new("https://app.sporeo.app/reset-password?userId=1&token=abc");

    [Fact]
    public void Create_ShouldCarryTheLinkInBothBodies()
    {
        var message = AdministratorInvitationEmail.Create(Recipient, Link, TimeSpan.FromHours(1));

        message.Kind.Should().Be(AdministratorInvitationEmail.Kind);
        message.To.Should().Be(Recipient);
        message.TextBody.Should().Contain(Link.AbsoluteUri);
        message.HtmlBody.Should().Contain("href=\"https://app.sporeo.app/reset-password?userId=1&amp;token=abc\"");
    }

    [Fact]
    public void Create_ShouldTellHowLongTheLinkIsValidAndWhatToDoAfterwards()
    {
        var message = AdministratorInvitationEmail.Create(Recipient, Link, TimeSpan.FromMinutes(90));

        message.TextBody.Should().Contain("valid for 90 minutes").And.Contain("Forgot password");
    }
}
