// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Contracts.Accounts;

/// <summary>
/// Confirms the e-mail address of an account with the parameters of an e-mail confirmation link.
/// </summary>
/// <param name="UserId">The <c>userId</c> query parameter of the link.</param>
/// <param name="Token">The <c>token</c> query parameter of the link, as it appears there.</param>
public sealed record ConfirmEmailRequest(Guid UserId, string Token);
