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
public sealed class EmailConfirmationRateLimitingTests(
    EmailConfirmationRateLimitingTests.RateLimitedEmailConfirmationApiFactory factory)
    : IClassFixture<EmailConfirmationRateLimitingTests.RateLimitedEmailConfirmationApiFactory>
{
    private const int Limit = 2;

    // One test, because the partitions of the factory are shared: a second test would start with spent permits.
    [Fact]
    public async Task EmailConfirmation_WhenClientExceedsItsLimits_ShouldReturnTooManyRequestsPerEndpoint()
    {
        var client = factory.CreateClient();

        for (var request = 0; request < Limit; request++)
        {
            (await ResendConfirmationAsync(client)).StatusCode.Should().Be(HttpStatusCode.Accepted);
        }

        using var rejectedResend = await ResendConfirmationAsync(client);
        rejectedResend.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        rejectedResend.Headers.RetryAfter.Should().NotBeNull();

        // The confirmation has a limit of its own, so asking for links does not use it up.
        for (var request = 0; request < Limit; request++)
        {
            (await ConfirmEmailAsync(client)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        using var rejectedConfirm = await ConfirmEmailAsync(client);
        rejectedConfirm.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await rejectedConfirm.Content.ReadAsStringAsync()).Should().Contain("RateLimiting.TooManyRequests");
    }

    private static Task<HttpResponseMessage> ResendConfirmationAsync(HttpClient client) =>
        client.PostAsJsonAsync(
            "/api/v1/auth/resend-confirmation",
            new ResendEmailConfirmationRequest($"nobody-{Guid.NewGuid():N}@sporeo.local"));

    private static Task<HttpResponseMessage> ConfirmEmailAsync(HttpClient client) =>
        client.PostAsJsonAsync(
            "/api/v1/auth/confirm-email",
            new ConfirmEmailRequest(Guid.NewGuid(), "not-a-token"));

    public sealed class RateLimitedEmailConfirmationApiFactory : IdentityTokenApiFactory
    {
        protected override string DatabaseName => "Sporeo_Identity_EmailConfirmationRateLimit_Tests";

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["Identity:RateLimiting:ResendConfirmation:PermitLimit"] = Limit.ToString(),
            ["Identity:RateLimiting:ConfirmEmail:PermitLimit"] = Limit.ToString()
        };
    }
}
