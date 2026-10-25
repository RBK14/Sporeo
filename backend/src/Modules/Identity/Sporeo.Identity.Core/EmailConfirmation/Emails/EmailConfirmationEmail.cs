using Sporeo.Identity.Core.Email;
using Sporeo.Identity.Core.Email.Model;

namespace Sporeo.Identity.Core.EmailConfirmation.Emails;

/// <summary>
/// The e-mail with the link that confirms the e-mail address of the account.
/// </summary>
public static class EmailConfirmationEmail
{
    /// <summary>
    /// The kind of e-mail, logged instead of its content.
    /// </summary>
    public const string Kind = "EmailConfirmation";

    private const string Subject = "Confirm your Sporeo e-mail address";
    private const string Heading = "Confirm your e-mail address";
    private const string ActionLabel = "Confirm e-mail address";

    /// <summary>
    /// Creates the e-mail.
    /// </summary>
    /// <param name="recipient">The account the link is for.</param>
    /// <param name="link">The link of the frontend page that confirms the address, see <see cref="FrontendLinks"/>.</param>
    /// <param name="expiresAfter">How long the link stays valid.</param>
    /// <returns>The rendered e-mail.</returns>
    public static EmailMessage Create(EmailRecipient recipient, Uri link, TimeSpan expiresAfter)
    {
        ArgumentNullException.ThrowIfNull(recipient);
        ArgumentNullException.ThrowIfNull(link);

        string[] paragraphs =
        [
            "Welcome to Sporeo! Follow the link below to confirm that this e-mail address belongs to you.",
            $"The link is valid for {LinkLifespan.Describe(expiresAfter)}. Once it expires, ask for a new one on the sign-in page.",
            "If you did not create a Sporeo account, ignore this e-mail."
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
