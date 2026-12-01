// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.BuildingBlocks.Application.Abstractions.Identity;

namespace Sporeo.BuildingBlocks.Api.Tests.Authentication;

/// <summary>
/// Validates real signed tokens. The signing key and the issuer are given to JwtBearer directly, in place of the
/// discovery document of the Identity service.
/// </summary>
public sealed class JwtAuthenticationEndToEndTests : IAsyncLifetime, IDisposable
{
    private const string Issuer = "https://identity.sporeo.test/";
    private const string Audience = "sporeo-api";

    private readonly RSA _rsa = RSA.Create(2048);
    private readonly RsaSecurityKey _signingKey;
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public JwtAuthenticationEndToEndTests()
    {
        _signingKey = new RsaSecurityKey(_rsa) { KeyId = "test-key" };
    }

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Production
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Configuration["Authentication:Jwt:Authority"] = Issuer;

        builder.Services
            .AddBuildingBlocksJwtAuthentication(builder.Configuration)
            .AddBuildingBlocksUserContext();

        // Registered after the building blocks, so it runs after their configuration and before JwtBearer reads
        // the authority: the static configuration replaces the discovery document.
        builder.Services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
        {
            var configuration = new OpenIdConnectConfiguration { Issuer = Issuer };
            configuration.SigningKeys.Add(_signingKey);
            options.Configuration = configuration;
        });

        _app = builder.Build();
        _app.UseAuthentication();
        _app.UseAuthorization();
        _app.MapGet("/me", (IUserContext user) => Results.Ok(user.UserId)).RequireAuthorization();
        _app.MapGet("/admin", () => Results.NoContent()).RequireAuthorization(AuthorizationPolicies.Admin);

        await _app.StartAsync();
        _client = new HttpClient { BaseAddress = new Uri(_app.Urls.Single()) };
    }

    [Fact]
    public async Task Request_ShouldBeUnauthorized_WithoutToken()
    {
        using var response = await _client.GetAsync("/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UserToken_ShouldExposeSubject_AndBeForbiddenOnAdminEndpoint()
    {
        var userId = Guid.NewGuid();
        var token = CreateToken(userId, ["User"]);

        using var me = await SendAsync("/me", token);
        using var admin = await SendAsync("/admin", token);

        me.StatusCode.Should().Be(HttpStatusCode.OK);
        (await me.Content.ReadAsStringAsync()).Should().Be($"\"{userId}\"");
        admin.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AdminToken_ShouldPassAdminPolicy()
    {
        var token = CreateToken(Guid.NewGuid(), ["Admin", "User"]);

        using var response = await SendAsync("/admin", token);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Token_ShouldBeRejected_WithWrongAudience()
    {
        var token = CreateToken(Guid.NewGuid(), ["User"], audience: "other-api");

        using var response = await SendAsync("/me", token);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Token_ShouldBeRejected_WhenItIsNotAnAccessToken()
    {
        var token = CreateToken(Guid.NewGuid(), ["User"], tokenType: "JWT");

        using var response = await SendAsync("/me", token);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Token_ShouldBeRejected_WhenExpiredBeyondClockSkew()
    {
        var token = CreateToken(Guid.NewGuid(), ["User"], expires: DateTime.UtcNow.AddMinutes(-2));

        using var response = await SendAsync("/me", token);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Token_ShouldBeRejected_WhenSignedWithAnotherKey()
    {
        using var otherRsa = RSA.Create(2048);
        var token = CreateToken(Guid.NewGuid(), ["User"], signingKey: new RsaSecurityKey(otherRsa) { KeyId = "test-key" });

        using var response = await SendAsync("/me", token);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
    }

    public void Dispose() => _rsa.Dispose();

    private Task<HttpResponseMessage> SendAsync(string path, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return _client.SendAsync(request);
    }

    private string CreateToken(
        Guid userId,
        string[] roles,
        string audience = Audience,
        string tokenType = "at+jwt",
        DateTime? expires = null,
        SecurityKey? signingKey = null)
    {
        var expiresAt = expires ?? DateTime.UtcNow.AddMinutes(10);
        var claims = new List<Claim>
        {
            new(SporeoClaimTypes.Subject, userId.ToString()),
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
}
