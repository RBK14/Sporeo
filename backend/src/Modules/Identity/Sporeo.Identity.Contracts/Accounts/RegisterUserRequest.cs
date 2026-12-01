// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Contracts.Accounts;

/// <summary>
/// Creates an account with the <c>User</c> role. The request has no role field on purpose: sign-up never grants more.
/// </summary>
/// <param name="Email">The e-mail address, which is also the sign-in name.</param>
/// <param name="Password">The password; it must meet the account password rules.</param>
/// <param name="DisplayName">The name shown to other users, 2 to 50 characters.</param>
public sealed record RegisterUserRequest(string Email, string Password, string DisplayName);
