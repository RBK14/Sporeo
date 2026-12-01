// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Collections.Immutable;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Sessions.Model;
using Sporeo.Identity.Infrastructure.Configuration;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Sporeo.Identity.Api.Sessions;

/// <summary>
/// Builds the principal that OpenIddict turns into the access and refresh tokens.
/// </summary>
internal static class TokenPrincipalFactory
{
    /// <summary>
    /// Private claim with the security stamp of the account. It has no destination, so it never reaches
    /// the access token; OpenIddict keeps every claim in the encrypted refresh token, where the refresh grant reads it.
    /// </summary>
    public const string SecurityStampClaim = "sporeo:security_stamp";

    /// <summary>
    /// Creates the principal of a signed-in account.
    /// </summary>
    /// <param name="account">The account, with the roles already filtered for the client.</param>
    /// <param name="scopes">
    /// The scopes requested on sign-in, or the scopes of the refresh token on refresh. Only <c>offline_access</c>
    /// is granted; without it no refresh token is issued.
    /// </param>
    /// <param name="options">The token settings.</param>
    /// <returns>The principal to sign in with the OpenIddict server scheme.</returns>
    public static ClaimsPrincipal Create(
        SignedInAccount account,
        IEnumerable<string> scopes,
        IdentityTokenOptions options)
    {
        var identity = new ClaimsIdentity(
            authenticationType: TokenValidationParameters.DefaultAuthenticationType,
            nameType: Claims.Name,
            roleType: Claims.Role);

        identity.SetClaim(Claims.Subject, account.Id.ToString())
            .SetClaim(Claims.Email, account.Email)
            .SetClaims(Claims.Role, [.. account.Roles])
            .SetClaim(SecurityStampClaim, account.SecurityStamp);

        identity.SetScopes(scopes.Where(scope => scope == Scopes.OfflineAccess).ToImmutableArray());
        identity.SetResources(options.Audience);

        if (account.Roles.Contains(Roles.Admin))
        {
            identity.SetRefreshTokenLifetime(options.AdminRefreshTokenLifetime);
        }

        identity.SetDestinations(claim => claim.Type == SecurityStampClaim
            ? []
            : [Destinations.AccessToken]);

        return new ClaimsPrincipal(identity);
    }
}
