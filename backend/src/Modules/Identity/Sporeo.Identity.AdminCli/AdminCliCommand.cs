// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Identity.AdminCli;

/// <summary>
/// The commands of the administrator CLI.
/// </summary>
public enum AdminCliCommandKind
{
    /// <summary>
    /// <c>--create-admin</c>: creates an administrator account without a password and e-mails the link that sets one.
    /// </summary>
    CreateAdmin,

    /// <summary>
    /// <c>--grant-admin</c>: grants the <c>Admin</c> role to an existing account.
    /// </summary>
    GrantAdmin,

    /// <summary>
    /// <c>--revoke-admin</c>: revokes the <c>Admin</c> role and ends the sessions of the account.
    /// </summary>
    RevokeAdmin
}

/// <summary>
/// A parsed command of the administrator CLI.
/// </summary>
/// <param name="Kind">The command.</param>
/// <param name="Email">The e-mail address of the target account.</param>
/// <param name="DisplayName">The display name of the account that <see cref="AdminCliCommandKind.CreateAdmin"/> creates.</param>
public sealed record AdminCliCommand(AdminCliCommandKind Kind, string Email, string? DisplayName = null)
{
    /// <summary>
    /// Gets the name of the command as typed, without the dashes; logged instead of the e-mail address.
    /// </summary>
    public string Name => Kind switch
    {
        AdminCliCommandKind.CreateAdmin => "create-admin",
        AdminCliCommandKind.GrantAdmin => "grant-admin",
        AdminCliCommandKind.RevokeAdmin => "revoke-admin",
        _ => throw new InvalidOperationException($"Unknown administrator CLI command {Kind}.")
    };
}
