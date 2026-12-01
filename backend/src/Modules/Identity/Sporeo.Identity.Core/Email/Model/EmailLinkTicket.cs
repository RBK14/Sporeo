// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Core.Email.Model;

/// <summary>
/// A one-time token issued for an account, ready to be sent in an e-mail link (password reset, e-mail confirmation).
/// </summary>
/// <remarks>
/// The token is created only when the e-mail is sent and travels in that e-mail alone: it is never logged, saved
/// or put into a message of the broker or the outbox.
/// </remarks>
/// <param name="UserId">The account identifier.</param>
/// <param name="Email">The e-mail address of the account, where the link goes.</param>
/// <param name="Token">The token, already encoded for a URL.</param>
/// <param name="ExpiresAfter">How long the token stays valid.</param>
public sealed record EmailLinkTicket(Guid UserId, string Email, string Token, TimeSpan ExpiresAfter);
