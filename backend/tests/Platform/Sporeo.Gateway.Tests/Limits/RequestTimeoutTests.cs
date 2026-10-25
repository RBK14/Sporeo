using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Sporeo.Gateway.Tests.Infrastructure;

namespace Sporeo.Gateway.Tests.Limits;

// The short default applies only to the requests these tests delay on purpose, so a busy test run cannot time out
// the others.
public sealed class RequestTimeoutTests(RequestTimeoutTests.ShortTimeoutGatewayFactory factory)
    : IClassFixture<RequestTimeoutTests.ShortTimeoutGatewayFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task ServiceThatAnswersTooLate_ShouldReturnGatewayTimeout()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/sports");
        request.Headers.Add(EchoBackend.DelayHeader, "30000");

        using var response = await _client.SendAsync(request);

        await RequestLimitsTests.ShouldBeProblemAsync(response, HttpStatusCode.GatewayTimeout);
    }

    [Fact]
    public async Task RouteWithItsOwnTimeout_ShouldWaitLongerThanTheDefault()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/venues/nearby");
        request.Headers.Add(EchoBackend.DelayHeader, "2000");

        using var response = await _client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var echo = await response.Content.ReadFromJsonAsync<EchoResponse>();
        echo!.Service.Should().Be(GatewayApiFactory.FixturesApi);
    }

    public sealed class ShortTimeoutGatewayFactory : GatewayApiFactory
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["Limits:RequestTimeout"] = "00:00:01",
            ["ReverseProxy:Routes:fixtures-venues:Timeout"] = "00:00:30"
        };
    }
}
