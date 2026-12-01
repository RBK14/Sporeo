// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Core.Email;

/// <summary>
/// Thrown when an e-mail could not be delivered to the mail server. Its message names the kind of e-mail and the
/// recipient's user id only, so logging it does not leak the address.
/// </summary>
public sealed class EmailDeliveryException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EmailDeliveryException"/> class.
    /// </summary>
    /// <param name="kind">The kind of e-mail that failed.</param>
    /// <param name="userId">The user id of the recipient.</param>
    /// <param name="innerException">
    /// The transport failure, when it does not carry the address; <see langword="null"/> otherwise.
    /// </param>
    public EmailDeliveryException(string kind, Guid userId, Exception? innerException = null)
        : base($"The {kind} e-mail to user {userId} could not be delivered.", innerException)
    {
        Kind = kind;
        UserId = userId;
    }

    /// <summary>
    /// Gets the kind of e-mail that failed.
    /// </summary>
    public string Kind { get; }

    /// <summary>
    /// Gets the user id of the recipient.
    /// </summary>
    public Guid UserId { get; }
}
