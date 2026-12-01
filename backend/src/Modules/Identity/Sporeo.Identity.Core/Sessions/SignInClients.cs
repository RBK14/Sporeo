// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using Sporeo.Identity.Core.Accounts;

namespace Sporeo.Identity.Core.Sessions;

/// <summary>
/// Client identifiers of the applications allowed to sign in. They are registered as OAuth clients
/// and sent as <c>client_id</c> in token requests, so they must not be renamed.
/// </summary>
public static class SignInClients
{
    /// <summary>
    /// The web application, including the administration panel.
    /// </summary>
    public const string Web = "sporeo-web";

    /// <summary>
    /// The mobile application.
    /// </summary>
    public const string Mobile = "sporeo-mobile";

    /// <summary>
    /// All registered clients.
    /// </summary>
    public static IReadOnlyList<string> All { get; } = [Web, Mobile];

    /// <summary>
    /// Returns the roles of the account that the client may receive. <see cref="Roles.Admin"/> is kept only for
    /// <see cref="Web"/>, which hosts the administration panel, so a token from any other client
    /// never carries it, not even for an administrator.
    /// </summary>
    /// <param name="clientId">The <c>client_id</c> of the token request.</param>
    /// <param name="roles">All roles of the account.</param>
    /// <returns>The roles allowed for the client.</returns>
    public static IReadOnlyCollection<string> RolesFor(string? clientId, IReadOnlyCollection<string> roles) =>
        string.Equals(clientId, Web, StringComparison.Ordinal)
            ? roles
            : roles.Where(role => role != Roles.Admin).ToArray();
}
