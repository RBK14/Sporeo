// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Text.Json;
using FluentAssertions;
using Sporeo.Identity.Api.Tests.Infrastructure;
using Sporeo.Identity.Core.Sessions;

namespace Sporeo.Identity.Api.Tests.Endpoints;

[Collection(IdentityPostgresCollection.Name)]
public sealed class LogoutTests(IdentityTokenApiFactory factory)
{
    private const string UserPassword = IdentityTokenApiFactory.UserPassword;

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Discovery_ShouldAdvertiseTheRevocationEndpoint()
    {
        using var document = JsonDocument.Parse(await _client.GetStringAsync("/.well-known/openid-configuration"));

        document.RootElement.GetProperty("revocation_endpoint").GetString()
            .Should().Be($"{IdentityTokenApiFactory.Issuer}connect/revoke");
    }

    [Fact]
    public async Task Revoke_RefreshToken_ShouldEndOnlyThatDevice()
    {
        var (_, email) = await factory.CreateUserAsync();
        var web = await TokenRequests.PasswordAsync(_client, email, UserPassword, SignInClients.Web);
        var mobile = await TokenRequests.PasswordAsync(_client, email, UserPassword, SignInClients.Mobile);

        var status = await TokenRequests.RevokeAsync(_client, web.RefreshToken!, SignInClients.Web);

        status.Should().Be(HttpStatusCode.OK);
        (await TokenRequests.RefreshAsync(_client, web.RefreshToken!, SignInClients.Web))
            .Error.Should().Be("invalid_grant");
        var mobileRefresh = await TokenRequests.RefreshAsync(_client, mobile.RefreshToken!, SignInClients.Mobile);
        mobileRefresh.StatusCode.Should().Be(HttpStatusCode.OK, mobileRefresh.ErrorDescription);
    }

    [Fact]
    public async Task Revoke_WithoutToken_ShouldKeepTheOAuthErrorFormat()
    {
        using var response = await _client.PostAsync("/connect/revoke", new FormUrlEncodedContent(
            new Dictionary<string, string> { ["client_id"] = SignInClients.Web }));

        // OpenIddict writes the body, so the status code pages leave the error in the OAuth format.
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (response.Content.Headers.ContentType?.MediaType).Should().Be("application/json");
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("error").GetString().Should().Be("invalid_request");
    }

    [Fact]
    public async Task Revoke_TokenOfAnotherClient_ShouldNotRevokeIt()
    {
        var (_, email) = await factory.CreateUserAsync();
        var mobile = await TokenRequests.PasswordAsync(_client, email, UserPassword, SignInClients.Mobile);

        await TokenRequests.RevokeAsync(_client, mobile.RefreshToken!, SignInClients.Web);

        var refreshed = await TokenRequests.RefreshAsync(_client, mobile.RefreshToken!, SignInClients.Mobile);
        refreshed.StatusCode.Should().Be(HttpStatusCode.OK, refreshed.ErrorDescription);
    }

    [Fact]
    public async Task RevokeAllSessions_ShouldEndEveryDeviceOfTheUserOnly()
    {
        var (_, email) = await factory.CreateUserAsync();
        var (_, otherEmail) = await factory.CreateUserAsync();
        var web = await TokenRequests.PasswordAsync(_client, email, UserPassword, SignInClients.Web);
        var mobile = await TokenRequests.PasswordAsync(_client, email, UserPassword, SignInClients.Mobile);
        var other = await TokenRequests.PasswordAsync(_client, otherEmail, UserPassword, SignInClients.Web);

        var status = await TokenRequests.RevokeAllSessionsAsync(_client, web.AccessToken);

        status.Should().Be(HttpStatusCode.NoContent);
        (await TokenRequests.RefreshAsync(_client, web.RefreshToken!, SignInClients.Web))
            .Error.Should().Be("invalid_grant");
        (await TokenRequests.RefreshAsync(_client, mobile.RefreshToken!, SignInClients.Mobile))
            .Error.Should().Be("invalid_grant");
        (await TokenRequests.RefreshAsync(_client, other.RefreshToken!, SignInClients.Web))
            .StatusCode.Should().Be(HttpStatusCode.OK, "the sessions of another account stay");
    }

    [Fact]
    public async Task RevokeAllSessions_DuringParallelFailedSignIns_ShouldEndTheSessions()
    {
        // Failed sign-ins write the same account row as the security stamp change, so the writes may collide.
        var (_, email) = await factory.CreateUserAsync();
        var signIn = await TokenRequests.PasswordAsync(_client, email, UserPassword);

        var failures = Enumerable.Range(0, 5)
            .Select(_ => TokenRequests.PasswordAsync(factory.CreateClient(), email, "Wrong1234"));
        var revoke = TokenRequests.RevokeAllSessionsAsync(factory.CreateClient(), signIn.AccessToken);
        await Task.WhenAll([.. failures, revoke]);

        (await revoke).Should().Be(HttpStatusCode.NoContent);
        (await TokenRequests.RefreshAsync(_client, signIn.RefreshToken!)).Error.Should().Be("invalid_grant");
    }

    [Fact]
    public async Task RevokeAllSessions_ShouldStillAllowANewSignIn()
    {
        var (_, email) = await factory.CreateUserAsync();
        var signIn = await TokenRequests.PasswordAsync(_client, email, UserPassword);
        await TokenRequests.RevokeAllSessionsAsync(_client, signIn.AccessToken);

        var again = await TokenRequests.PasswordAsync(_client, email, UserPassword);
        var refreshed = await TokenRequests.RefreshAsync(_client, again.RefreshToken!);

        again.StatusCode.Should().Be(HttpStatusCode.OK, again.ErrorDescription);
        refreshed.StatusCode.Should().Be(HttpStatusCode.OK, refreshed.ErrorDescription);
    }

    [Fact]
    public async Task RevokeAllSessions_WithoutToken_ShouldReturnUnauthorized()
    {
        var status = await TokenRequests.RevokeAllSessionsAsync(_client, accessToken: null);

        status.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task RevokeAllSessions_WithRefreshTokenAsBearer_ShouldReturnUnauthorized()
    {
        var (_, email) = await factory.CreateUserAsync();
        var signIn = await TokenRequests.PasswordAsync(_client, email, UserPassword);

        var status = await TokenRequests.RevokeAllSessionsAsync(_client, signIn.RefreshToken);

        status.Should().Be(HttpStatusCode.Unauthorized);
        (await TokenRequests.RefreshAsync(_client, signIn.RefreshToken!))
            .StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
