using FluentAssertions;
using Sporeo.Identity.Core.Email.Model;
using Sporeo.Identity.Core.EmailConfirmation.Emails;

namespace Sporeo.Identity.Core.Tests.EmailConfirmation;

public sealed class EmailConfirmationEmailTests
{
    private static readonly EmailRecipient Recipient = new(Guid.NewGuid(), "player@sporeo.local");
    private static readonly Uri Link = new("https://app.sporeo.app/confirm-email?userId=1&token=abc");

    [Fact]
    public void Create_ShouldCarryTheLinkInBothBodies()
    {
        var message = EmailConfirmationEmail.Create(Recipient, Link, TimeSpan.FromDays(1));

        message.Kind.Should().Be(EmailConfirmationEmail.Kind);
        message.To.Should().Be(Recipient);
        message.TextBody.Should().Contain(Link.AbsoluteUri);
        message.HtmlBody.Should().Contain("href=\"https://app.sporeo.app/confirm-email?userId=1&amp;token=abc\"");
    }

    [Theory]
    [InlineData(60, "1 hour")]
    [InlineData(1440, "24 hours")]
    public void Create_ShouldTellHowLongTheLinkIsValid(int minutes, string expected)
    {
        var message = EmailConfirmationEmail.Create(Recipient, Link, TimeSpan.FromMinutes(minutes));

        message.TextBody.Should().Contain($"valid for {expected}");
    }
}
