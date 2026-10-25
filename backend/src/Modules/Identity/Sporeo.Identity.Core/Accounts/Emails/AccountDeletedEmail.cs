using Sporeo.Identity.Core.Email;
using Sporeo.Identity.Core.Email.Model;

namespace Sporeo.Identity.Core.Accounts.Emails;

/// <summary>
/// The notice that the account was deleted, so an owner who did not do it learns about it.
/// It carries no link and no token: there is nothing left to sign in to.
/// </summary>
public static class AccountDeletedEmail
{
    /// <summary>
    /// The kind of e-mail, logged instead of its content.
    /// </summary>
    public const string Kind = "AccountDeleted";

    private const string Subject = "Your Sporeo account was deleted";
    private const string Heading = "Your account was deleted";

    /// <summary>
    /// Creates the e-mail.
    /// </summary>
    /// <param name="recipient">The deleted account, with the address it had.</param>
    /// <returns>The rendered e-mail.</returns>
    public static EmailMessage Create(EmailRecipient recipient)
    {
        ArgumentNullException.ThrowIfNull(recipient);

        string[] paragraphs =
        [
            "Your Sporeo account was deleted and every device was signed out. The data tied to it is being removed.",
            "You can sign up again with the same e-mail address at any time; it starts a new, empty account."
        ];

        return new EmailMessage(
            recipient,
            Kind,
            Subject,
            EmailLayout.Text(Heading, paragraphs),
            EmailLayout.Html(Heading, paragraphs));
    }
}
