// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Api.Authentication;

namespace Sporeo.Fixtures.Api.Tests;

/// <summary>
/// Authenticates a request that carries <see cref="RolesHeader"/> as a user with those roles, under the claim types of
/// the access tokens. A request without the header stays anonymous, so the challenge answers 401.
/// </summary>
public sealed class TestAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Test";

    /// <summary>
    /// The header with the comma-separated roles of the user.
    /// </summary>
    public const string RolesHeader = "X-Test-Roles";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(RolesHeader, out var header))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new List<Claim> { new(SporeoClaimTypes.Subject, Guid.NewGuid().ToString()) };
        claims.AddRange(header.ToString()
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(role => new Claim(SporeoClaimTypes.Role, role)));

        // The same name and role claim types as JwtBearer, so RequireRole reads the role claims.
        var identity = new ClaimsIdentity(claims, SchemeName, SporeoClaimTypes.Subject, SporeoClaimTypes.Role);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
