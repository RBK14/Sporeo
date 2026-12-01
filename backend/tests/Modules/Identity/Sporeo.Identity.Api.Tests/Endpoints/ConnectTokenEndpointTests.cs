// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Sporeo.BuildingBlocks.Api.Authentication;
using Sporeo.Identity.Api.Tests.Infrastructure;
using Sporeo.Identity.Core.Accounts;
using Sporeo.Identity.Core.Sessions;
using Sporeo.Identity.Infrastructure.Accounts;

namespace Sporeo.Identity.Api.Tests.Endpoints;

[Collection(IdentityPostgresCollection.Name)]
public sealed class ConnectTokenEndpointTests(IdentityTokenApiFactory factory)
{
    private const string Admin = IdentityTokenApiFactory.AdminEmail;
    private const string AdminPassword = IdentityTokenApiFactory.AdminPassword;
    private const string UserPassword = IdentityTokenApiFactory.UserPassword;

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Password_AdminFromWeb_ShouldIssueTokensWithAdminRole()
    {
        var response = await TokenRequests.PasswordAsync(_client, Admin, AdminPassword);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.RefreshToken.Should().NotBeNullOrEmpty();

        var token = response.ReadAccessToken();
        token.Typ.Should().Be(JwtAuthenticationOptions.AccessTokenType, "resource services accept only this token type");
        token.Issuer.Should().Be(IdentityTokenApiFactory.Issuer);
        token.Audiences.Should().ContainSingle().Which.Should().Be("sporeo-api");
        Guid.TryParse(token.Subject, out _).Should().BeTrue();
        token.GetClaim("email").Value.Should().Be(Admin);
        response.Roles().Should().BeEquivalentTo([Roles.Admin, Roles.User]);
        token.Claims.Should().NotContain(claim => claim.Type.Contains("security_stamp"));
    }

    [Fact]
    public async Task Password_AdminFromMobile_ShouldIssueTokensWithoutAdminRole()
    {
        var response = await TokenRequests.PasswordAsync(_client, Admin, AdminPassword, SignInClients.Mobile);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Roles().Should().BeEquivalentTo([Roles.User]);
    }

    [Fact]
    public async Task Password_WithoutOfflineAccess_ShouldIssueNoRefreshToken()
    {
        var response = await TokenRequests.PasswordAsync(_client, Admin, AdminPassword, scope: null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.AccessToken.Should().NotBeNullOrEmpty();
        response.RefreshToken.Should().BeNull();
    }

    [Theory]
    [InlineData(Admin, "Wrong1234")]
    [InlineData("nobody@sporeo.local", UserPassword)]
    public async Task Password_WithInvalidCredentials_ShouldReturnInvalidGrant(string username, string password)
    {
        var response = await TokenRequests.PasswordAsync(_client, username, password);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Error.Should().Be("invalid_grant");
        response.ErrorCode.Should().Be("SignIn.InvalidCredentials");
        response.AccessToken.Should().BeNull();
    }

    [Fact]
    public async Task Password_AfterTooManyFailures_ShouldReportLockoutEvenWithCorrectPassword()
    {
        var (_, email) = await factory.CreateUserAsync();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await TokenRequests.PasswordAsync(_client, email, "Wrong1234");
        }

        var response = await TokenRequests.PasswordAsync(_client, email, UserPassword);

        response.Error.Should().Be("invalid_grant");
        response.ErrorCode.Should().Be("SignIn.LockedOut");
        response.ErrorDescription.Should().Contain("locked");
    }

    [Fact]
    public async Task Password_AfterASuccessfulSignIn_ShouldCountTheFailuresFromZeroAgain()
    {
        // One failure short of the lockout each time: only the reset on success keeps the account open.
        var (_, email) = await factory.CreateUserAsync();
        for (var round = 0; round < 2; round++)
        {
            for (var attempt = 0; attempt < 4; attempt++)
            {
                (await TokenRequests.PasswordAsync(_client, email, "Wrong1234")).ErrorCode.Should().Be("SignIn.InvalidCredentials");
            }

            var response = await TokenRequests.PasswordAsync(_client, email, UserPassword);

            response.StatusCode.Should().Be(HttpStatusCode.OK, response.ErrorDescription);
        }
    }

    [Fact]
    public async Task Password_ParallelFailures_ShouldAllCountTowardsLockout()
    {
        // Parallel attempts collide on the concurrency stamp of the account; each of them still has to be counted.
        var (id, email) = await factory.CreateUserAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 5)
            .Select(_ => TokenRequests.PasswordAsync(factory.CreateClient(), email, "Wrong1234")));

        await using var scope = factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = await userManager.FindByIdAsync(id.ToString());
        responses.Should().OnlyContain(response => response.Error == "invalid_grant");
        (await userManager.IsLockedOutAsync(user!)).Should().BeTrue();
    }

    [Fact]
    public async Task Password_WithoutClientId_ShouldBeRejected()
    {
        var response = await TokenRequests.PasswordAsync(_client, Admin, AdminPassword, clientId: null);

        // OpenIddict accepts no anonymous clients, so it rejects the request before the endpoint runs.
        response.Error.Should().Be("invalid_client", response.ErrorDescription);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.AccessToken.Should().BeNull();
    }

    [Fact]
    public async Task Password_FromUnknownClient_ShouldBeRejected()
    {
        var response = await TokenRequests.PasswordAsync(_client, Admin, AdminPassword, clientId: "unknown-client");

        response.StatusCode.Should().NotBe(HttpStatusCode.OK);
        response.Error.Should().Be("invalid_client");
    }

    [Fact]
    public async Task ClientCredentialsGrant_ShouldBeUnsupported()
    {
        var response = await TokenRequests.SendAsync(_client, new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = SignInClients.Web
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Error.Should().Be("unsupported_grant_type");
    }

    [Fact]
    public async Task TokenRequest_WithJsonBody_ShouldBeRejectedAsOAuthError()
    {
        using var response = await _client.PostAsync(
            "/connect/token",
            new StringContent("""{"grant_type":"password"}""", System.Text.Encoding.UTF8, "application/json"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("\"error\"");
    }

    [Fact]
    public async Task Refresh_WithTokenFromAnotherClient_ShouldReturnInvalidGrant()
    {
        // A refresh token is bound to the client that received it. Otherwise a stolen mobile token of an administrator
        // could be refreshed as sporeo-web and come back with the Admin role.
        var signIn = await TokenRequests.PasswordAsync(_client, Admin, AdminPassword, SignInClients.Mobile);

        var refreshed = await TokenRequests.RefreshAsync(_client, signIn.RefreshToken!, SignInClients.Web);

        refreshed.Error.Should().Be("invalid_grant");
        refreshed.AccessToken.Should().BeNull();
    }

    [Fact]
    public async Task Refresh_ShouldIssueNewTokenPair()
    {
        var signIn = await TokenRequests.PasswordAsync(_client, Admin, AdminPassword);

        var refreshed = await TokenRequests.RefreshAsync(_client, signIn.RefreshToken!);

        refreshed.StatusCode.Should().Be(HttpStatusCode.OK);
        refreshed.AccessToken.Should().NotBeNullOrEmpty();
        refreshed.RefreshToken.Should().NotBeNullOrEmpty().And.NotBe(signIn.RefreshToken);
        refreshed.Roles().Should().BeEquivalentTo([Roles.Admin, Roles.User]);
    }

    [Fact]
    public async Task Refresh_WithReusedToken_ShouldReturnInvalidGrantAndRevokeTheSession()
    {
        var signIn = await TokenRequests.PasswordAsync(_client, Admin, AdminPassword);
        var refreshed = await TokenRequests.RefreshAsync(_client, signIn.RefreshToken!);

        var reused = await TokenRequests.RefreshAsync(_client, signIn.RefreshToken!);
        var afterReuse = await TokenRequests.RefreshAsync(_client, refreshed.RefreshToken!);

        reused.Error.Should().Be("invalid_grant");
        afterReuse.Error.Should().Be("invalid_grant");
    }

    [Fact]
    public async Task Refresh_AfterSecurityStampChange_ShouldReturnInvalidGrant()
    {
        var (id, email) = await factory.CreateUserAsync();
        var signIn = await TokenRequests.PasswordAsync(_client, email, UserPassword);

        await WithUserAsync(id, (userManager, user) => userManager.UpdateSecurityStampAsync(user));
        var refreshed = await TokenRequests.RefreshAsync(_client, signIn.RefreshToken!);

        refreshed.Error.Should().Be("invalid_grant");
    }

    [Fact]
    public async Task Refresh_AfterLockoutFromFailedSignIns_ShouldKeepSession()
    {
        var (_, email) = await factory.CreateUserAsync();
        var signIn = await TokenRequests.PasswordAsync(_client, email, UserPassword);
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await TokenRequests.PasswordAsync(_client, email, "Wrong1234");
        }

        var refreshed = await TokenRequests.RefreshAsync(_client, signIn.RefreshToken!);

        refreshed.StatusCode.Should().Be(HttpStatusCode.OK, refreshed.ErrorDescription);
        refreshed.AccessToken.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Refresh_AfterRoleChange_ShouldIssueCurrentRoles()
    {
        var (id, email) = await factory.CreateUserAsync();
        var signIn = await TokenRequests.PasswordAsync(_client, email, UserPassword);
        signIn.Roles().Should().BeEquivalentTo([Roles.User]);

        await WithUserAsync(id, (userManager, user) => userManager.AddToRoleAsync(user, Roles.Admin));
        var refreshed = await TokenRequests.RefreshAsync(_client, signIn.RefreshToken!);

        refreshed.Roles().Should().BeEquivalentTo([Roles.Admin, Roles.User]);
    }

    [Fact]
    public async Task Refresh_FromMobile_ShouldKeepAdminRoleOut()
    {
        var signIn = await TokenRequests.PasswordAsync(_client, Admin, AdminPassword, SignInClients.Mobile);

        var refreshed = await TokenRequests.RefreshAsync(_client, signIn.RefreshToken!, SignInClients.Mobile);

        refreshed.StatusCode.Should().Be(HttpStatusCode.OK);
        refreshed.Roles().Should().BeEquivalentTo([Roles.User]);
    }

    [Fact]
    public async Task AccessToken_ShouldValidateWithDiscoveryAndJwks()
    {
        var signIn = await TokenRequests.PasswordAsync(_client, Admin, AdminPassword);
        var configurationManager = new ConfigurationManager<OpenIdConnectConfiguration>(
            $"{IdentityTokenApiFactory.Issuer}.well-known/openid-configuration",
            new OpenIdConnectConfigurationRetriever(),
            new HttpDocumentRetriever(_client) { RequireHttps = false });

        var configuration = await configurationManager.GetConfigurationAsync(CancellationToken.None);
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(signIn.AccessToken, new TokenValidationParameters
        {
            ValidIssuer = IdentityTokenApiFactory.Issuer,
            ValidAudience = "sporeo-api",
            IssuerSigningKeys = configuration.SigningKeys
        });

        configuration.Issuer.Should().Be(IdentityTokenApiFactory.Issuer);
        configuration.TokenEndpoint.Should().Be($"{IdentityTokenApiFactory.Issuer}connect/token");
        result.IsValid.Should().BeTrue(result.Exception?.Message);
    }

    [Fact]
    public async Task Discovery_BehindGateway_ShouldListEndpointsUnderIssuer()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/.well-known/openid-configuration");
        request.Headers.Host = "identity-api:8080";

        using var response = await _client.SendAsync(request);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        document.RootElement.GetProperty("issuer").GetString().Should().Be(IdentityTokenApiFactory.Issuer);
        document.RootElement.GetProperty("token_endpoint").GetString()
            .Should().Be($"{IdentityTokenApiFactory.Issuer}connect/token");
        document.RootElement.GetProperty("revocation_endpoint").GetString()
            .Should().Be($"{IdentityTokenApiFactory.Issuer}connect/revoke");
        document.RootElement.GetProperty("jwks_uri").GetString()
            .Should().Be($"{IdentityTokenApiFactory.Issuer}.well-known/jwks");
    }

    private async Task WithUserAsync(Guid id, Func<UserManager<User>, User, Task<IdentityResult>> action)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = await userManager.FindByIdAsync(id.ToString());
        (await action(userManager, user!)).Succeeded.Should().BeTrue();
    }
}
