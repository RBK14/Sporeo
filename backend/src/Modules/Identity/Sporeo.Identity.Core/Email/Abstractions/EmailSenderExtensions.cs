// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Identity.Core.Email.Model;

namespace Sporeo.Identity.Core.Email.Abstractions;

/// <summary>
/// Helpers for <see cref="IEmailSender"/>.
/// </summary>
public static class EmailSenderExtensions
{
    /// <summary>
    /// Sends one e-mail on a best-effort basis: a failed delivery is reported by the result instead of an exception.
    /// </summary>
    /// <remarks>
    /// For courtesy e-mails, where the work of the caller is done whether the e-mail arrives or not. It does not log
    /// the failure, because <see cref="IEmailSender.SendAsync"/> logs it before it throws. Any exception other than
    /// <see cref="EmailDeliveryException"/> propagates.
    /// </remarks>
    /// <param name="sender">The e-mail sender.</param>
    /// <param name="message">The e-mail to send.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns><see langword="true"/> when the mail server accepted the e-mail; <see langword="false"/> when the delivery failed.</returns>
    public static async Task<bool> TrySendAsync(
        this IEmailSender sender,
        EmailMessage message,
        CancellationToken cancellationToken)
    {
        try
        {
            await sender.SendAsync(message, cancellationToken);
            return true;
        }
        catch (EmailDeliveryException)
        {
            return false;
        }
    }
}
