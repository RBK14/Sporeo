using FluentAssertions;
using Sporeo.Identity.Core.Email.Model;
using Sporeo.Identity.Core.Passwords.Emails;

namespace Sporeo.Identity.Core.Tests.Passwords;

public sealed class PasswordEmailsTests
{
    private static readonly EmailRecipient Recipient = new(Guid.NewGuid(), "player@sporeo.local");
    private static readonly Uri Link = new("https://app.sporeo.app/reset-password?userId=1&token=abc");

    [Fact]
    public void PasswordReset_ShouldCarryTheLinkInBothBodies()
    {
        var message = PasswordResetEmail.Create(Recipient, Link, TimeSpan.FromHours(1));

        message.Kind.Should().Be(PasswordResetEmail.Kind);
        message.To.Should().Be(Recipient);
        message.TextBody.Should().Contain(Link.AbsoluteUri);
        message.HtmlBody.Should().Contain("href=\"https://app.sporeo.app/reset-password?userId=1&amp;token=abc\"");
    }

    [Theory]
    [InlineData(60, "1 hour")]
    [InlineData(120, "2 hours")]
    [InlineData(30, "30 minutes")]
    [InlineData(90, "90 minutes")]
    public void PasswordReset_ShouldTellHowLongTheLinkIsValid(int minutes, string expected)
    {
        var message = PasswordResetEmail.Create(Recipient, Link, TimeSpan.FromMinutes(minutes));

        message.TextBody.Should().Contain($"valid for {expected}");
    }

    [Fact]
    public void PasswordChanged_ShouldCarryNoLink()
    {
        var message = PasswordChangedEmail.Create(Recipient);

        message.Kind.Should().Be(PasswordChangedEmail.Kind);
        message.To.Should().Be(Recipient);
        message.HtmlBody.Should().NotContain("<a ");
        message.TextBody.Should().NotContain("token");
    }
}
