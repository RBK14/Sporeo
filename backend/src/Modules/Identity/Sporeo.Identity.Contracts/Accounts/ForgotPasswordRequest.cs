// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Contracts.Accounts;

/// <summary>
/// Asks for a password reset link. The answer is the same whether the address has an account or not.
/// </summary>
/// <param name="Email">The e-mail address of the account.</param>
public sealed record ForgotPasswordRequest(string Email);
