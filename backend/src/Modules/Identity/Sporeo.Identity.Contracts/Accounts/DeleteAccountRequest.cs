// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Contracts.Accounts;

/// <summary>
/// Deletes the account of the signed-in user for good.
/// </summary>
/// <param name="Password">
/// The current password of the account. It confirms that the owner, not just someone holding an access token,
/// asks for the deletion.
/// </param>
public sealed record DeleteAccountRequest(string Password);
