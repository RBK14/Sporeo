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
public sealed class PasswordResetRateLimitingTests(PasswordResetRateLimitingTests.RateLimitedPasswordResetApiFactory factory)
    : IClassFixture<PasswordResetRateLimitingTests.RateLimitedPasswordResetApiFactory>
{
    private const int Limit = 2;

    // One test, because the partitions of the factory are shared: a second test would start with spent permits.
    [Fact]
    public async Task PasswordReset_WhenClientExceedsItsLimits_ShouldReturnTooManyRequestsPerEndpoint()
    {
        var client = factory.CreateClient();

        for (var request = 0; request < Limit; request++)
        {
            (await ForgotPasswordAsync(client)).StatusCode.Should().Be(HttpStatusCode.Accepted);
        }

        using var rejectedForgot = await ForgotPasswordAsync(client);
        rejectedForgot.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        rejectedForgot.Headers.RetryAfter.Should().NotBeNull();

        // The reset has a limit of its own, so asking for links does not use it up.
        for (var request = 0; request < Limit; request++)
        {
            (await ResetPasswordAsync(client)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        using var rejectedReset = await ResetPasswordAsync(client);
        rejectedReset.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        (await rejectedReset.Content.ReadAsStringAsync()).Should().Contain("RateLimiting.TooManyRequests");
    }

    private static Task<HttpResponseMessage> ForgotPasswordAsync(HttpClient client) =>
        client.PostAsJsonAsync(
            "/api/v1/auth/forgot-password",
            new ForgotPasswordRequest($"nobody-{Guid.NewGuid():N}@sporeo.local"));

    private static Task<HttpResponseMessage> ResetPasswordAsync(HttpClient client) =>
        client.PostAsJsonAsync(
            "/api/v1/auth/reset-password",
            new ResetPasswordRequest(Guid.NewGuid(), "not-a-token", "NewPlayer123"));

    public sealed class RateLimitedPasswordResetApiFactory : IdentityTokenApiFactory
    {
        protected override string DatabaseName => "Sporeo_Identity_PasswordResetRateLimit_Tests";

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["Identity:RateLimiting:ForgotPassword:PermitLimit"] = Limit.ToString(),
            ["Identity:RateLimiting:ResetPassword:PermitLimit"] = Limit.ToString()
        };
    }
}
