// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Sporeo.Identity.Api.Tests.Infrastructure;
using Sporeo.Identity.Contracts.Accounts;

namespace Sporeo.Identity.Api.Tests.Endpoints;

[Collection(IdentityPostgresCollection.Name)]
public sealed class RegistrationRateLimitingTests(RegistrationRateLimitingTests.RateLimitedRegistrationApiFactory factory)
    : IClassFixture<RegistrationRateLimitingTests.RateLimitedRegistrationApiFactory>
{
    private const int RegisterLimit = 2;

    // One test, because the partitions of the factory are shared: a second test would start with spent permits.
    [Fact]
    public async Task Register_WhenClientExceedsItsLimit_ShouldReturnTooManyRequestsWithoutBlockingSignIn()
    {
        var client = factory.CreateClient();

        for (var request = 0; request < RegisterLimit; request++)
        {
            (await RegisterAsync(client)).StatusCode.Should().Be(HttpStatusCode.Created);
        }

        using var rejected = await RegisterAsync(client);

        rejected.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        rejected.Headers.RetryAfter.Should().NotBeNull();
        (await rejected.Content.ReadAsStringAsync()).Should().Contain("RateLimiting.TooManyRequests");

        // Sign-ups and sign-ins are counted apart.
        var signIn = await TokenRequests.PasswordAsync(
            client,
            IdentityTokenApiFactory.AdminEmail,
            IdentityTokenApiFactory.AdminPassword);
        signIn.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static Task<HttpResponseMessage> RegisterAsync(HttpClient client) =>
        client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterUserRequest($"player-{Guid.NewGuid():N}@sporeo.local", "Player123", "Player"));

    public sealed class RateLimitedRegistrationApiFactory : IdentityTokenApiFactory
    {
        protected override string DatabaseName => "Sporeo_Identity_RegisterRateLimit_Tests";

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["Identity:RateLimiting:Register:PermitLimit"] = RegisterLimit.ToString(),
            ["Identity:RateLimiting:Register:Window"] = "00:10:00"
        };
    }
}
