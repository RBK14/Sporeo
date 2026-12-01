// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.Core.Accounts;

/// <summary>
/// Names of the account roles. They end up in the <c>role</c> claim of access tokens,
/// so other services depend on them and they must not be renamed.
/// </summary>
public static class Roles
{
    /// <summary>
    /// Administrators of the platform. Granted only by the service CLI or the development seed, never over HTTP.
    /// </summary>
    public const string Admin = "Admin";

    /// <summary>
    /// Every registered account.
    /// </summary>
    public const string User = "User";

    /// <summary>
    /// All roles the service knows about. Each of them is created when the database is initialized.
    /// </summary>
    public static IReadOnlyList<string> All { get; } = [Admin, User];
}
