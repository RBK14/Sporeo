// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Core.Accounts.Model;

/// <summary>
/// The data needed to create an account.
/// </summary>
/// <param name="Email">The e-mail address, which also serves as the user name.</param>
/// <param name="Password">The password, or <see langword="null"/> for an account that sets its password later through a link.</param>
/// <param name="Roles">The roles granted to the account, from <see cref="Accounts.Roles"/>.</param>
/// <param name="EmailConfirmed">Whether the e-mail address is already known to belong to the account owner.</param>
/// <param name="DisplayName">
/// The name shown to other users. The account does not keep it; it travels in the registration event to the profile.
/// </param>
public sealed record NewAccount(
    string Email,
    string? Password,
    IReadOnlyCollection<string> Roles,
    bool EmailConfirmed,
    string DisplayName);
