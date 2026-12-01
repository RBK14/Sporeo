// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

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
            $"The link is valid for {EmailLayout.DescribeLifespan(expiresAfter)} and works once. Setting a new password signs you out of every device.",
            "If you did not ask for this, ignore this e-mail: your password stays unchanged."
        ];
        var action = new EmailAction(ActionLabel, link);

        return EmailLayout.Compose(recipient, Kind, Subject, Heading, paragraphs, action);
    }
}
