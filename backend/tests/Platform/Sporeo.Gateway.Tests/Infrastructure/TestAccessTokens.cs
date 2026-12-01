// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Sporeo.BuildingBlocks.Api.Authentication;

namespace Sporeo.Gateway.Tests.Infrastructure;

/// <summary>
/// Signs access tokens the way the Identity service does. <see cref="Configuration"/> hands the gateway the issuer and
/// the signing key in place of the discovery document.
/// </summary>
public sealed class TestAccessTokens : IDisposable
{
    public const string Issuer = "https://gateway.sporeo.test/";
    public const string Audience = "sporeo-api";

    private readonly RSA _rsa = RSA.Create(2048);
    private readonly RsaSecurityKey _signingKey;

    public TestAccessTokens()
    {
        _signingKey = new RsaSecurityKey(_rsa) { KeyId = "test-key" };
    }

    /// <summary>
    /// Gets the discovery configuration of the issuer, with its signing key.
    /// </summary>
    public OpenIdConnectConfiguration Configuration
    {
        get
        {
            var configuration = new OpenIdConnectConfiguration { Issuer = Issuer };
            configuration.SigningKeys.Add(_signingKey);

            return configuration;
        }
    }

    /// <summary>
    /// Creates an access token of a user with the given roles.
    /// </summary>
    public string Create(
        string[] roles,
        string audience = Audience,
        string tokenType = JwtAuthenticationOptions.AccessTokenType,
        DateTime? expires = null,
        SecurityKey? signingKey = null)
    {
        var expiresAt = expires ?? DateTime.UtcNow.AddMinutes(10);
        var claims = new List<Claim>
        {
            new(SporeoClaimTypes.Subject, Guid.NewGuid().ToString()),
            new(SporeoClaimTypes.Email, "user@sporeo.test")
        };
        claims.AddRange(roles.Select(role => new Claim(SporeoClaimTypes.Role, role)));

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = expiresAt.AddMinutes(-10),
            NotBefore = expiresAt.AddMinutes(-10),
            Expires = expiresAt,
            TokenType = tokenType,
            SigningCredentials = new SigningCredentials(signingKey ?? _signingKey, SecurityAlgorithms.RsaSha256)
        });
    }

    /// <summary>
    /// Creates an access token of a user with the <c>User</c> role, like one of <c>sporeo-mobile</c>.
    /// </summary>
    public string User() => Create(["User"]);

    /// <summary>
    /// Creates an access token of an administrator, with the roles a <c>sporeo-web</c> token carries.
    /// </summary>
    public string Admin() => Create([AuthorizationPolicies.AdminRole, "User"]);

    public void Dispose() => _rsa.Dispose();
}
