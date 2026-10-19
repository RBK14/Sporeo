using Sporeo.Identity.Core.Accounts;

namespace Sporeo.Identity.Core.Sessions;

/// <summary>
/// Decides which account roles a client may receive in its tokens.
/// </summary>
public static class TokenRolePolicy
{
    /// <summary>
    /// Returns the roles of the account that the client may receive. <see cref="Roles.Admin"/> is kept only for
    /// <see cref="SignInClients.Web"/>, which hosts the administration panel, so a token from any other client
    /// never carries it, not even for an administrator.
    /// </summary>
    /// <param name="clientId">The <c>client_id</c> of the token request.</param>
    /// <param name="roles">All roles of the account.</param>
    /// <returns>The roles allowed for the client.</returns>
    public static IReadOnlyCollection<string> RolesFor(string? clientId, IReadOnlyCollection<string> roles) =>
        string.Equals(clientId, SignInClients.Web, StringComparison.Ordinal)
            ? roles
            : roles.Where(role => role != Roles.Admin).ToArray();
}
