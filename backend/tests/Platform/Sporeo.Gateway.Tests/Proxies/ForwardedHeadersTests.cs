using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Sporeo.BuildingBlocks.Api.Proxies;
using Sporeo.Gateway.Tests.Infrastructure;
using Sporeo.Testing.AspNetCore;

namespace Sporeo.Gateway.Tests.Proxies;

public sealed class ForwardedHeadersTests(ForwardedHeadersTests.TrustedTerminatorGatewayFactory factory)
    : IClassFixture<ForwardedHeadersTests.TrustedTerminatorGatewayFactory>
{
    private const string TlsTerminator = "10.0.0.4";
    private const string Client = "203.0.113.7";

    [Fact]
    public async Task ForwardedHeadersOfAnUntrustedSender_ShouldBeReplacedWithItsOwnAddressAndScheme()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/sports").From("198.51.100.20");
        request.Headers.Add("X-Forwarded-For", "1.2.3.4");
        request.Headers.Add("X-Forwarded-Proto", "https");
        request.Headers.Add("X-Forwarded-Host", "evil.example");

        var echo = await SendAsync(request);

        echo.Headers["X-Forwarded-For"].Should().Be("198.51.100.20");
        echo.Headers["X-Forwarded-Proto"].Should().Be("http");
        echo.Headers["X-Forwarded-Host"].Should().Be("localhost");
    }

    [Fact]
    public async Task ForwardedHeadersOfTheTrustedTlsTerminator_ShouldReachTheServiceWithTheOriginalClient()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/sports").From(TlsTerminator);
        request.Headers.Add("X-Forwarded-For", Client);
        request.Headers.Add("X-Forwarded-Proto", "https");

        var echo = await SendAsync(request);

        echo.Headers["X-Forwarded-For"].Should().Be(Client);
        echo.Headers["X-Forwarded-Proto"].Should().Be("https");
    }

    [Fact]
    public async Task ForwardedHeadersOfTheTrustedTlsTerminator_ShouldPassOnlyTheClientNearestToIt()
    {
        // The terminator appends the address it saw; whatever the client wrote before it cannot be verified.
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/sports").From(TlsTerminator);
        request.Headers.Add("X-Forwarded-For", $"1.2.3.4, {Client}");
        request.Headers.Add("X-Forwarded-Proto", "https");

        var echo = await SendAsync(request);

        echo.Headers["X-Forwarded-For"].Should().Be(Client);
    }

    [Fact]
    public void InvalidTrustedProxy_ShouldStopTheGateway()
    {
        using var invalid = new InvalidTrustedProxyGatewayFactory();

        var start = () => invalid.Services;

        start.Should().Throw<OptionsValidationException>()
            .Which.OptionsType.Should().Be<TrustedProxyOptions>();
    }

    private async Task<EchoResponse> SendAsync(HttpRequestMessage request)
    {
        using var response = await factory.CreateClient().SendAsync(request);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<EchoResponse>())!;
    }

    public sealed class TrustedTerminatorGatewayFactory : GatewayApiFactory
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["ForwardedHeaders:KnownProxies:0"] = TlsTerminator
        };
    }

    // Validation runs before the gateway forwards anything, so this factory needs no running backends.
    private sealed class InvalidTrustedProxyGatewayFactory : GatewayApiFactory
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["ForwardedHeaders:KnownProxies:0"] = "gateway"
        };
    }
}
