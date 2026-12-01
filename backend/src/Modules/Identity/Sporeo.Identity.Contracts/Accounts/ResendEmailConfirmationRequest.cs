// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Contracts.Accounts;

/// <summary>
/// Asks for a new e-mail confirmation link. The answer is the same whether the address has an unconfirmed account or not.
/// </summary>
/// <param name="Email">The e-mail address of the account.</param>
public sealed record ResendEmailConfirmationRequest(string Email);
