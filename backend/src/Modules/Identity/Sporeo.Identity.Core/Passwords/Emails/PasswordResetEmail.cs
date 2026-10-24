using Sporeo.Identity.Core.Email;
using Sporeo.Identity.Core.Email.Model;

namespace Sporeo.Identity.Core.Passwords.Emails;

/// <summary>
/// The e-mail with the link that sets a new password.
/// </summary>
public static class PasswordResetEmail
{
    /// <summary>
    /// The kind of e-mail, logged instead of its content.
    /// </summary>
    public const string Kind = "PasswordReset";

    private const string Subject = "Reset your Sporeo password";
    private const string Heading = "Reset your password";
    private const string ActionLabel = "Set a new password";

    /// <summary>
    /// Creates the e-mail.
    /// </summary>
    /// <param name="recipient">The account the link is for.</param>
    /// <param name="link">The link of the frontend page that sets the new password, see <see cref="FrontendLinks"/>.</param>
    /// <param name="expiresAfter">How long the link stays valid.</param>
    /// <returns>The rendered e-mail.</returns>
    public static EmailMessage Create(EmailRecipient recipient, Uri link, TimeSpan expiresAfter)
    {
        ArgumentNullException.ThrowIfNull(recipient);
        ArgumentNullException.ThrowIfNull(link);

        string[] paragraphs =
        [
            "We received a request to reset the password of your Sporeo account. Follow the link below to set a new one.",
            $"The link is valid for {DescribeLifespan(expiresAfter)} and works once. Setting a new password signs you out of every device.",
            "If you did not ask for this, ignore this e-mail: your password stays unchanged."
        ];
        var action = new EmailAction(ActionLabel, link);

        return new EmailMessage(
            recipient,
            Kind,
            Subject,
            EmailLayout.Text(Heading, paragraphs, action),
            EmailLayout.Html(Heading, paragraphs, action));
    }

    // Whole hours read better than minutes; the lifespan is validated to at least 5 minutes.
    private static string DescribeLifespan(TimeSpan lifespan) =>
        lifespan.TotalMinutes % 60 == 0
            ? Plural((int)lifespan.TotalHours, "hour")
            : Plural((int)Math.Ceiling(lifespan.TotalMinutes), "minute");

    private static string Plural(int count, string unit) => count == 1 ? $"1 {unit}" : $"{count} {unit}s";
}
