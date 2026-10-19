using System.Net;
using FluentAssertions;
using Sporeo.Identity.Api.Tests.Infrastructure;
using Sporeo.Identity.Core.Sessions;

namespace Sporeo.Identity.Api.Tests.Endpoints;

[Collection(IdentitySqlServerCollection.Name)]
public sealed class TokenRateLimitingTests(TokenRateLimitingTests.RateLimitedTokenApiFactory factory)
    : IClassFixture<TokenRateLimitingTests.RateLimitedTokenApiFactory>
{
    private const int PermitLimit = 2;

    [Fact]
    public async Task TokenRequests_OverTheLimit_ShouldReturnTooManyRequestsWithRetryAfter()
    {
        var client = factory.CreateClient();
        var form = new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["client_id"] = SignInClients.Web,
            ["username"] = IdentityTokenApiFactory.AdminEmail,
            ["password"] = "Wrong1234"
        };

        for (var request = 0; request < PermitLimit; request++)
        {
            using var allowed = await client.PostAsync("/connect/token", new FormUrlEncodedContent(form));
            allowed.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        using var rejected = await client.PostAsync("/connect/token", new FormUrlEncodedContent(form));

        rejected.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        rejected.Headers.RetryAfter.Should().NotBeNull();
        (await rejected.Content.ReadAsStringAsync()).Should().Contain("RateLimiting.TooManyRequests");
    }

    public sealed class RateLimitedTokenApiFactory : IdentityTokenApiFactory
    {
        protected override string DatabaseName => "Sporeo_Identity_RateLimit_Tests";

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["Identity:RateLimiting:Token:PermitLimit"] = PermitLimit.ToString(),
            ["Identity:RateLimiting:Token:Window"] = "00:10:00"
        };
    }
}
