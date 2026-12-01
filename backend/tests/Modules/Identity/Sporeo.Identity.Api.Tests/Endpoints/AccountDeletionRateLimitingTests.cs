// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using FluentAssertions;
using Sporeo.Identity.Api.Tests.Infrastructure;

namespace Sporeo.Identity.Api.Tests.Endpoints;

[Collection(IdentityPostgresCollection.Name)]
public sealed class AccountDeletionRateLimitingTests(AccountDeletionRateLimitingTests.RateLimitedAccountDeletionApiFactory factory)
    : IClassFixture<AccountDeletionRateLimitingTests.RateLimitedAccountDeletionApiFactory>
{
    private const int Limit = 2;

    // One test, because the partitions of the factory are shared: a second test would start with spent permits.
    [Fact]
    public async Task DeleteAccount_WhenClientExceedsItsLimit_ShouldReturnTooManyRequests()
    {
        var client = factory.CreateClient();
        var (_, email) = await factory.CreateUserAsync();
        var signIn = await TokenRequests.PasswordAsync(client, email, IdentityTokenApiFactory.UserPassword);

        for (var request = 0; request < Limit; request++)
        {
            using var response = await TokenRequests.DeleteAccountAsync(client, signIn.AccessToken, "Wrong1234");
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        using var rejected = await TokenRequests.DeleteAccountAsync(
            client,
            signIn.AccessToken,
            IdentityTokenApiFactory.UserPassword);

        rejected.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        rejected.Headers.RetryAfter.Should().NotBeNull();
        (await rejected.Content.ReadAsStringAsync()).Should().Contain("RateLimiting.TooManyRequests");
        (await TokenRequests.PasswordAsync(client, email, IdentityTokenApiFactory.UserPassword))
            .StatusCode.Should().Be(HttpStatusCode.OK, "the rejected request deleted nothing");
    }

    public sealed class RateLimitedAccountDeletionApiFactory : IdentityTokenApiFactory
    {
        protected override string DatabaseName => "Sporeo_Identity_AccountDeletionRateLimit_Tests";

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["Identity:RateLimiting:DeleteAccount:PermitLimit"] = Limit.ToString()
        };
    }
}
