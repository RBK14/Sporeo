using Sporeo.Identity.Core.Email;
using Sporeo.Identity.Core.Email.Model;

namespace Sporeo.Identity.Core.Administrators.Emails;

/// <summary>
/// The e-mail with the link that sets the first password of an administrator account created by the CLI.
/// The link is a password reset link, so the frontend page that sets a new password handles it.
/// </summary>
public static class AdministratorInvitationEmail
{
    /// <summary>
    /// The kind of e-mail, logged instead of its content.
    /// </summary>
    public const string Kind = "AdministratorInvitation";

    private const string Subject = "Set your Sporeo administrator password";
    private const string Heading = "Your administrator account is ready";
    private const string ActionLabel = "Set your password";

    /// <summary>
    /// Creates the e-mail.
    /// </summary>
    /// <param name="recipient">The new administrator account.</param>
    /// <param name="link">The link of the frontend page that sets the password, see <see cref="FrontendLinks.PasswordReset"/>.</param>
    /// <param name="expiresAfter">How long the link stays valid.</param>
    /// <returns>The rendered e-mail.</returns>
    public static EmailMessage Create(EmailRecipient recipient, Uri link, TimeSpan expiresAfter)
    {
        ArgumentNullException.ThrowIfNull(recipient);
        ArgumentNullException.ThrowIfNull(link);

        string[] paragraphs =
        [
            "An administrator account of Sporeo was created for this e-mail address. Follow the link below to set its password.",
            $"The link is valid for {LinkLifespan.Describe(expiresAfter)} and works once. Once it expires, use \"Forgot password\" on the sign-in page to get a new one.",
            "If you did not expect this, tell the Sporeo team: nobody can sign in to the account until a password is set."
        ];
        var action = new EmailAction(ActionLabel, link);

        return new EmailMessage(
            recipient,
            Kind,
            Subject,
            EmailLayout.Text(Heading, paragraphs, action),
            EmailLayout.Html(Heading, paragraphs, action));
    }
}
