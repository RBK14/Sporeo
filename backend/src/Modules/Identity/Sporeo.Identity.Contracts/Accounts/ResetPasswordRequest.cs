// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Contracts.Accounts;

/// <summary>
/// Sets a new password with the parameters of a password reset link.
/// </summary>
/// <param name="UserId">The <c>userId</c> query parameter of the link.</param>
/// <param name="Token">The <c>token</c> query parameter of the link, as it appears there.</param>
/// <param name="NewPassword">The new password; it must meet the account password rules.</param>
public sealed record ResetPasswordRequest(Guid UserId, string Token, string NewPassword);
