// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Identity.Core.Email.Model;

namespace Sporeo.Identity.Core.Email.Abstractions;

/// <summary>
/// Sends e-mails to account holders. The implementation hides the mail transport, so Core does not depend on SMTP.
/// </summary>
public interface IEmailSender
{
    /// <summary>
    /// Sends one e-mail and completes once the mail server has accepted it.
    /// </summary>
    /// <remarks>
    /// A failed delivery is an infrastructure failure, not a business error, so it throws: a consumer gets its retries,
    /// and a request that sends on a best-effort basis catches <see cref="EmailDeliveryException"/>. The implementation
    /// logs the failure before it throws, with the kind of e-mail and the user id only, so the callers do not log it again.
    /// </remarks>
    /// <param name="message">The e-mail to send.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task that completes when the e-mail has been handed over to the mail server.</returns>
    /// <exception cref="EmailDeliveryException">Thrown when the mail server cannot be reached or rejects the e-mail.</exception>
    /// <exception cref="OperationCanceledException">Thrown when <paramref name="cancellationToken"/> is canceled.</exception>
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
