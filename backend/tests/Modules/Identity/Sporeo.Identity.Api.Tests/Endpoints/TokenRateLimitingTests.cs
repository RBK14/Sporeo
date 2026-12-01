// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using FluentAssertions;
using Sporeo.Identity.Api.Tests.Infrastructure;

namespace Sporeo.Identity.Api.Tests.Endpoints;

[Collection(IdentityPostgresCollection.Name)]
public sealed class TokenRateLimitingTests(TokenRateLimitingTests.RateLimitedTokenApiFactory factory)
    : IClassFixture<TokenRateLimitingTests.RateLimitedTokenApiFactory>
{
    private const int PasswordLimit = 3;
    private const int RefreshLimit = 2;

    // One test, because the partitions of the factory are shared: a second test would start with spent permits.
    [Fact]
    public async Task TokenRequests_ShouldCountSignInsAndRefreshesApart()
    {
        var client = factory.CreateClient();
        const string admin = IdentityTokenApiFactory.AdminEmail;

        var signIn = await TokenRequests.PasswordAsync(client, admin, IdentityTokenApiFactory.AdminPassword);
        signIn.StatusCode.Should().Be(HttpStatusCode.OK);
        for (var request = 1; request < PasswordLimit; request++)
        {
            (await TokenRequests.PasswordAsync(client, admin, "Wrong1234")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        using var rejectedSignIn = await PostPasswordAsync(client, admin);

        rejectedSignIn.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        rejectedSignIn.Headers.RetryAfter.Should().NotBeNull();
        (await rejectedSignIn.Content.ReadAsStringAsync()).Should().Contain("RateLimiting.TooManyRequests");

        // Spent sign-in permits do not block refreshes, which have a limit of their own.
        var refreshToken = signIn.RefreshToken!;
        for (var request = 0; request < RefreshLimit; request++)
        {
            var refreshed = await TokenRequests.RefreshAsync(client, refreshToken);
            refreshed.StatusCode.Should().Be(HttpStatusCode.OK);
            refreshToken = refreshed.RefreshToken!;
        }

        var rejectedRefresh = await TokenRequests.RefreshAsync(client, refreshToken);

        rejectedRefresh.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    private static Task<HttpResponseMessage> PostPasswordAsync(HttpClient client, string username) =>
        client.PostAsync("/connect/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = "sporeo-web",
            ["username"] = username,
            ["password"] = "Wrong1234"
        }));

    public sealed class RateLimitedTokenApiFactory : IdentityTokenApiFactory
    {
        protected override string DatabaseName => "Sporeo_Identity_RateLimit_Tests";

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["Identity:RateLimiting:Password:PermitLimit"] = PasswordLimit.ToString(),
            ["Identity:RateLimiting:Password:Window"] = "00:10:00",
            ["Identity:RateLimiting:Refresh:PermitLimit"] = RefreshLimit.ToString(),
            ["Identity:RateLimiting:Refresh:Window"] = "00:10:00"
        };
    }
}
