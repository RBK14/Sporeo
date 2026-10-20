using OpenIddict.Abstractions;
using Sporeo.Identity.Core.Sessions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Sporeo.Identity.Infrastructure.Tokens;

/// <summary>
/// The OAuth clients registered in the token server. The seed creates or updates them on every <c>--migrate</c>,
/// so a permission added here reaches existing databases.
/// </summary>
internal static class TokenClients
{
    /// <summary>
    /// Creates the descriptors of all clients. Both are public: they run on the user's device and keep no secret.
    /// </summary>
    public static IReadOnlyList<OpenIddictApplicationDescriptor> Create() =>
    [
        Describe(SignInClients.Web, "Sporeo Web", ApplicationTypes.Web),
        Describe(SignInClients.Mobile, "Sporeo Mobile", ApplicationTypes.Native)
    ];

    private static OpenIddictApplicationDescriptor Describe(string clientId, string displayName, string applicationType) => new()
    {
        ClientId = clientId,
        DisplayName = displayName,
        ApplicationType = applicationType,
        ClientType = ClientTypes.Public,
        // offline_access needs no scope permission: the refresh token grant permission governs refresh tokens.
        Permissions =
        {
            Permissions.Endpoints.Token,
            Permissions.Endpoints.Revocation,
            Permissions.GrantTypes.Password,
            Permissions.GrantTypes.RefreshToken
        }
    };
}
