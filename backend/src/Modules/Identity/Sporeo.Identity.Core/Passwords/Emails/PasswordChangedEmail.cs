using Sporeo.Identity.Core.Email;
using Sporeo.Identity.Core.Email.Model;

namespace Sporeo.Identity.Core.Passwords.Emails;

/// <summary>
/// The notice that the password of the account was changed, so an owner who did not do it learns about it.
/// It carries no link and no token.
/// </summary>
public static class PasswordChangedEmail
{
    /// <summary>
    /// The kind of e-mail, logged instead of its content.
    /// </summary>
    public const string Kind = "PasswordChanged";

    private const string Subject = "Your Sporeo password was changed";
    private const string Heading = "Your password was changed";

    /// <summary>
    /// Creates the e-mail.
    /// </summary>
    /// <param name="recipient">The account whose password was changed.</param>
    /// <returns>The rendered e-mail.</returns>
    public static EmailMessage Create(EmailRecipient recipient)
    {
        ArgumentNullException.ThrowIfNull(recipient);

        string[] paragraphs =
        [
            "The password of your Sporeo account was just changed, and every device was signed out.",
            "If you did not do this, reset your password at once with \"Forgot password\" on the sign-in page."
        ];

        return new EmailMessage(
            recipient,
            Kind,
            Subject,
            EmailLayout.Text(Heading, paragraphs),
            EmailLayout.Html(Heading, paragraphs));
    }
}
