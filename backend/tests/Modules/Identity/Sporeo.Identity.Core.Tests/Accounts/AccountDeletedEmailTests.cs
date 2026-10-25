using FluentAssertions;
using Sporeo.Identity.Core.Accounts.Emails;
using Sporeo.Identity.Core.Email.Model;

namespace Sporeo.Identity.Core.Tests.Accounts;

public sealed class AccountDeletedEmailTests
{
    private static readonly EmailRecipient Recipient = new(Guid.NewGuid(), "player@sporeo.local");

    [Fact]
    public void Create_ShouldAddressTheFormerAccountWithoutALink()
    {
        var message = AccountDeletedEmail.Create(Recipient);

        message.Kind.Should().Be(AccountDeletedEmail.Kind);
        message.To.Should().Be(Recipient);
        message.Subject.Should().NotBeNullOrWhiteSpace();
        message.HtmlBody.Should().NotContain("<a ");
        message.TextBody.Should().NotContain("token").And.NotContain("http");
    }
}
