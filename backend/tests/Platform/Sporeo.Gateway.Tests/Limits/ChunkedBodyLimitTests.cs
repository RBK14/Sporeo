using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Sporeo.Gateway.Tests.Infrastructure;

namespace Sporeo.Gateway.Tests.Limits;

/// <summary>
/// A chunked body declares no length, so only the server can cut it off. The in-memory test server enforces no limit,
/// so the gateway runs on Kestrel here.
/// </summary>
public sealed class ChunkedBodyLimitTests(ChunkedBodyLimitTests.KestrelGatewayFactory factory)
    : IClassFixture<ChunkedBodyLimitTests.KestrelGatewayFactory>
{
    private const int MaxRequestBodySize = 1024;

    [Fact]
    public async Task ChunkedBodyOverTheLimit_ShouldBeRefusedWithProblemDetails()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/register")
        {
            Content = new StringContent(new string('a', MaxRequestBodySize * 4))
        };
        request.Headers.TransferEncodingChunked = true;

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.RequestEntityTooLarge);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem!.Status.Should().Be((int)HttpStatusCode.RequestEntityTooLarge);
    }

    public sealed class KestrelGatewayFactory : GatewayApiFactory
    {
        public KestrelGatewayFactory() => UseKestrel(0);

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["Limits:MaxRequestBodySize"] = MaxRequestBodySize.ToString()
        };
    }
}
