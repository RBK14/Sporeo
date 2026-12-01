// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Core.Email.Model;

/// <summary>
/// A rendered e-mail, sent as plain text with an HTML alternative. Each kind of e-mail has its own class that
/// creates it, with the shared markup of <see cref="EmailLayout"/>.
/// </summary>
/// <param name="To">The recipient.</param>
/// <param name="Kind">
/// A stable name of the kind of e-mail, e.g. <c>PasswordReset</c>. Logged together with the recipient's user id;
/// the address, the content and any token in it are never logged.
/// </param>
/// <param name="Subject">The subject line.</param>
/// <param name="TextBody">The plain-text body.</param>
/// <param name="HtmlBody">The HTML body.</param>
public sealed record EmailMessage(
    EmailRecipient To,
    string Kind,
    string Subject,
    string TextBody,
    string HtmlBody);
