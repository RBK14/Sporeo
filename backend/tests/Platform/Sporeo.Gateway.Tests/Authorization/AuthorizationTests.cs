// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using FluentAssertions;
using Microsoft.IdentityModel.Tokens;
using Sporeo.BuildingBlocks.Api.Problems;
using Sporeo.Gateway.Tests.Infrastructure;

namespace Sporeo.Gateway.Tests.Authorization;

public sealed class AuthorizationTests(GatewayApiFactory factory) : IClassFixture<GatewayApiFactory>
{
    [Fact]
    public async Task AdminRoute_ShouldBeUnauthorizedWithoutTokenAndNotReachTheService()
    {
        var path = UniquePath("/api/v1/admin/providers");

        using var response = await factory.CreateClient().GetAsync(path);

        await response.ShouldBeProblemAsync(HttpStatusCode.Unauthorized, ApiErrors.Auth.Unauthorized.Code);
        factory.ReceivedRequests.Should().NotContain(request => request.Path == path);
    }

    [Fact]
    public async Task AdminRoute_ShouldBeForbiddenForAUserAndNotReachTheService()
    {
        var path = UniquePath("/api/v1/admin/providers");

        using var response = await factory.CreateClient(factory.Tokens.User()).GetAsync(path);

        await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden, ApiErrors.Auth.Forbidden.Code);
        factory.ReceivedRequests.Should().NotContain(request => request.Path == path);
    }

    [Fact]
    public async Task AdminRoute_ShouldReachTheServiceWithAnAdministratorToken()
    {
        var echo = await factory.CreateClient(factory.Tokens.Admin())
            .GetFromJsonAsync<EchoResponse>("/api/v1/admin/providers");

        echo!.Service.Should().Be(GatewayApiFactory.FixturesApi);
    }

    [Fact]
    public async Task MeRoute_ShouldBeUnauthorizedWithoutTokenAndNotReachTheService()
    {
        var path = UniquePath("/api/v1/me/profile");

        using var response = await factory.CreateClient().GetAsync(path);

        await response.ShouldBeProblemAsync(HttpStatusCode.Unauthorized, ApiErrors.Auth.Unauthorized.Code);
        factory.ReceivedRequests.Should().NotContain(request => request.Path == path);
        response.Headers.WwwAuthenticate.Should().ContainSingle(header => header.Scheme == "Bearer");
    }

    [Fact]
    public async Task MeRoute_ShouldReachTheServiceWithAUserToken()
    {
        var echo = await factory.CreateClient(factory.Tokens.User())
            .GetFromJsonAsync<EchoResponse>("/api/v1/me/profile");

        echo!.Service.Should().Be(GatewayApiFactory.IdentityApi);
    }

    public static TheoryData<string> InvalidTokens => new()
    {
        "wrong-audience",
        "not-an-access-token",
        "expired",
        "another-key",
        "malformed"
    };

    [Theory]
    [MemberData(nameof(InvalidTokens))]
    public async Task MeRoute_ShouldBeUnauthorizedWithAnInvalidTokenAndNotReachTheService(string kind)
    {
        var path = UniquePath("/api/v1/me/profile");

        using var response = await factory.CreateClient(InvalidToken(kind)).GetAsync(path);

        await response.ShouldBeProblemAsync(HttpStatusCode.Unauthorized, ApiErrors.Auth.Unauthorized.Code);
        factory.ReceivedRequests.Should().NotContain(request => request.Path == path);
    }

    [Theory]
    [InlineData("POST", "/connect/token", GatewayApiFactory.IdentityApi)]
    [InlineData("POST", "/connect/revoke", GatewayApiFactory.IdentityApi)]
    [InlineData("GET", "/.well-known/openid-configuration", GatewayApiFactory.IdentityApi)]
    [InlineData("GET", "/.well-known/jwks", GatewayApiFactory.IdentityApi)]
    [InlineData("POST", "/api/v1/auth/register", GatewayApiFactory.IdentityApi)]
    [InlineData("GET", "/api/v1/locations/autocomplete", GatewayApiFactory.LocationApi)]
    [InlineData("GET", "/api/v1/sports", GatewayApiFactory.FixturesApi)]
    [InlineData("GET", "/api/v1/leagues", GatewayApiFactory.FixturesApi)]
    [InlineData("GET", "/api/v1/fixtures/nearby", GatewayApiFactory.FixturesApi)]
    [InlineData("GET", "/api/v1/venues/3fa85f64-5717-4562-b3fc-2c963f66afa6", GatewayApiFactory.FixturesApi)]
    public async Task AnonymousRoute_ShouldReachTheServiceWithoutToken(string method, string path, string service)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        using var response = await factory.CreateClient().SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var echo = await response.Content.ReadFromJsonAsync<EchoResponse>();
        echo!.Service.Should().Be(service);
        echo.Headers.Should().NotContainKey("Authorization");
    }

    [Theory]
    [InlineData("/connect/token")]
    [InlineData("/connect/revoke")]
    public async Task AnonymousRoute_ShouldReachTheServiceWithAnExpiredToken(string path)
    {
        // A client whose access token expired still refreshes it and signs out.
        var token = InvalidToken("expired");
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await factory.CreateClient().SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var echo = await response.Content.ReadFromJsonAsync<EchoResponse>();
        echo!.Service.Should().Be(GatewayApiFactory.IdentityApi);
        echo.Headers["Authorization"].Should().Be($"Bearer {token}");
    }

    [Fact]
    public async Task AcceptedToken_ShouldReachTheServiceUnchangedWithoutIdentityHeaders()
    {
        var token = factory.Tokens.Admin();

        var anonymous = await factory.CreateClient().GetFromJsonAsync<EchoResponse>("/api/v1/sports");
        var authenticated = await factory.CreateClient(token).GetFromJsonAsync<EchoResponse>("/api/v1/admin/providers");

        authenticated!.Headers["Authorization"].Should().Be($"Bearer {token}");
        authenticated.Headers.Keys.Except(["Authorization"])
            .Should().BeEquivalentTo(anonymous!.Headers.Keys, "the gateway adds no headers of the user's identity");
    }

    // Each rejected request has its own path, so no request of another test can stand for it at the backend.
    private static string UniquePath(string prefix) => $"{prefix}/{Guid.NewGuid()}";

    private string InvalidToken(string kind)
    {
        switch (kind)
        {
            case "wrong-audience":
                return factory.Tokens.Create(["User"], audience: "other-api");
            case "not-an-access-token":
                return factory.Tokens.Create(["User"], tokenType: "JWT");
            case "expired":
                return factory.Tokens.Create(["User"], expires: DateTime.UtcNow.AddMinutes(-2));
            case "another-key":
                using (var rsa = RSA.Create(2048))
                {
                    return factory.Tokens.Create(["User"], signingKey: new RsaSecurityKey(rsa) { KeyId = "test-key" });
                }
            case "malformed":
                return "not-a-jwt";
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
        }
    }
}
