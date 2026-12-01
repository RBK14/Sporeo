// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Server;
using OpenIddict.Validation;
using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.Identity.Api.Tests.Infrastructure;

namespace Sporeo.Identity.Api.Tests.Sessions;

public sealed class TokenValidationRegistrationTests(IdentityApiFactory factory) : IClassFixture<IdentityApiFactory>
{
    [Fact]
    public void LocalValidation_ShouldAcceptTheAudienceOfTheResourceServices()
    {
        var options = factory.Services.GetRequiredService<IOptionsMonitor<OpenIddictValidationOptions>>().CurrentValue;

        options.Audiences.Should().ContainSingle().Which.Should().Be(new JwtAuthenticationOptions().Audience);
    }
}

/// <summary>
/// Signs copies of a real access token with the server key to check what the local validation accepts.
/// </summary>
[Collection(IdentityPostgresCollection.Name)]
public sealed class TokenValidationTests(IdentityTokenApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task AccessToken_ForAnotherAudience_ShouldBeRejected()
    {
        var (_, email) = await factory.CreateUserAsync();
        var signIn = await TokenRequests.PasswordAsync(_client, email, IdentityTokenApiFactory.UserPassword);
        var issued = signIn.ReadAccessToken();

        var foreign = Resign(issued, audience: "other-api");
        var rejected = await TokenRequests.RevokeAllSessionsAsync(_client, foreign);

        rejected.Should().Be(HttpStatusCode.Unauthorized);
        (await TokenRequests.RefreshAsync(_client, signIn.RefreshToken!)).StatusCode.Should().Be(HttpStatusCode.OK);

        // The same copy with the issued audience is accepted, so the rejection above comes from the audience alone.
        var own = Resign(issued, audience: issued.Audiences.Single());
        (await TokenRequests.RevokeAllSessionsAsync(_client, own)).Should().Be(HttpStatusCode.NoContent);
    }

    private string Resign(JsonWebToken issued, string audience)
    {
        var serverOptions = factory.Services.GetRequiredService<IOptionsMonitor<OpenIddictServerOptions>>().CurrentValue;

        var claims = issued.Claims
            .Where(claim => claim.Type is not (JwtRegisteredClaimNames.Aud or JwtRegisteredClaimNames.Iss
                or JwtRegisteredClaimNames.Exp or JwtRegisteredClaimNames.Nbf or JwtRegisteredClaimNames.Iat))
            .GroupBy(claim => claim.Type)
            .ToDictionary(
                group => group.Key,
                group => group.Count() == 1 ? (object)group.Single().Value : group.Select(claim => claim.Value).ToArray());

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            TokenType = issued.Typ,
            Issuer = issued.Issuer,
            Audience = audience,
            IssuedAt = issued.IssuedAt,
            NotBefore = issued.ValidFrom,
            Expires = issued.ValidTo,
            Claims = claims,
            SigningCredentials = serverOptions.SigningCredentials.First()
        });
    }
}
