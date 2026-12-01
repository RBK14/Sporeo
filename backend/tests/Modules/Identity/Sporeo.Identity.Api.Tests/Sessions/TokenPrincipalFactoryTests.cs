// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using OpenIddict.Abstractions;
using Sporeo.Identity.Api.Sessions;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Sessions.Model;
using Sporeo.Identity.Infrastructure.Configuration;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace Sporeo.Identity.Api.Tests.Sessions;

public sealed class TokenPrincipalFactoryTests
{
    private static readonly IdentityTokenOptions Options = new()
    {
        Issuer = new Uri("http://localhost/"),
        AdminRefreshTokenLifetime = TimeSpan.FromHours(12)
    };

    [Fact]
    public void Create_ShouldPutAccountClaimsIntoAccessTokenOnly()
    {
        var account = new SignedInAccount(Guid.NewGuid(), "player@sporeo.local", [Roles.User], "stamp-1");

        var principal = TokenPrincipalFactory.Create(account, [Scopes.OfflineAccess], Options);

        principal.GetClaim(Claims.Subject).Should().Be(account.Id.ToString());
        principal.GetClaim(Claims.Email).Should().Be(account.Email);
        principal.GetClaims(Claims.Role).Should().BeEquivalentTo([Roles.User]);
        principal.GetClaim(TokenPrincipalFactory.SecurityStampClaim).Should().Be("stamp-1");

        foreach (var claim in principal.Claims)
        {
            claim.GetDestinations().Should().BeEquivalentTo(
                claim.Type == TokenPrincipalFactory.SecurityStampClaim ? [] : new[] { Destinations.AccessToken },
                claim.Type);
        }
    }

    [Fact]
    public void Create_ShouldGrantOnlyOfflineAccessAndTheApiResource()
    {
        var account = new SignedInAccount(Guid.NewGuid(), "player@sporeo.local", [Roles.User], "stamp-1");

        var principal = TokenPrincipalFactory.Create(account, [Scopes.OfflineAccess, Scopes.OpenId, "api"], Options);

        principal.GetScopes().Should().BeEquivalentTo([Scopes.OfflineAccess]);
        principal.GetResources().Should().BeEquivalentTo(["sporeo-api"]);
    }

    [Fact]
    public void Create_ForAdmin_ShouldShortenRefreshTokenLifetime()
    {
        var admin = new SignedInAccount(Guid.NewGuid(), "admin@sporeo.local", [Roles.Admin, Roles.User], "stamp-1");
        var user = admin with { Roles = [Roles.User] };

        TokenPrincipalFactory.Create(admin, [], Options).GetRefreshTokenLifetime().Should().Be(TimeSpan.FromHours(12));
        TokenPrincipalFactory.Create(user, [], Options).GetRefreshTokenLifetime().Should().BeNull();
    }
}
