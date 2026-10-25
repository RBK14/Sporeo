using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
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

        await response.ShouldBeProblemAsync(HttpStatusCode.GatewayTimeout);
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

    [Fact]
    public async Task TimeoutBeforeTheProxy_ShouldBeDescribedWithProblemDetails()
    {
        // A timeout outside the proxy, e.g. while JwtBearer reads discovery, is written by the policy itself.
        var policy = factory.Services.GetRequiredService<IOptions<RequestTimeoutOptions>>().Value.DefaultPolicy!;
        var context = new DefaultHttpContext { RequestServices = factory.Services };
        context.Request.Headers.Accept = "application/json";
        context.Response.Body = new MemoryStream();

        await policy.WriteTimeoutResponse!(context);

        context.Response.StatusCode.Should().Be(StatusCodes.Status504GatewayTimeout);
        context.Response.ContentType.Should().Be("application/problem+json");
        context.Response.Body.Position = 0;
        var problem = await JsonSerializer.DeserializeAsync<ProblemDetails>(
            context.Response.Body,
            JsonSerializerOptions.Web);
        problem!.Status.Should().Be(StatusCodes.Status504GatewayTimeout);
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
