using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Sockets;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Sporeo.Gateway.Limits;
using Sporeo.Gateway.Tests.Infrastructure;

namespace Sporeo.Gateway.Tests.Limits;

public sealed class RequestLimitsTests(RequestLimitsTests.SmallBodyGatewayFactory factory)
    : IClassFixture<RequestLimitsTests.SmallBodyGatewayFactory>
{
    private const int MaxRequestBodySize = 1024;
    private const string FormContentType = "application/x-www-form-urlencoded";

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task BodyWithinTheLimit_ShouldReachTheService()
    {
        var body = new string('a', MaxRequestBodySize);

        using var response = await _client.PostAsync("/connect/token", new StringContent(body));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var echo = await response.Content.ReadFromJsonAsync<EchoResponse>();
        echo!.Body.Should().Be(body);
    }

    [Fact]
    public async Task BodyOverTheLimit_ShouldReturnPayloadTooLargeFromTheGatewayWithoutReachingAnyService()
    {
        var body = $"grant_type=password&username={new string('a', MaxRequestBodySize)}";
        using var content = new StringContent(body, MediaTypeHeaderValue.Parse(FormContentType));

        using var response = await _client.PostAsync("/api/v1/auth/register", content);

        await ShouldBeProblemAsync(response, HttpStatusCode.RequestEntityTooLarge);
        factory.ReceivedRequests.Should().NotContain(request => request.Path == "/api/v1/auth/register");
    }

    [Fact]
    public async Task ServiceThatCannotBeReached_ShouldReturnBadGateway()
    {
        using var unreachable = new UnreachableLocationGatewayFactory();
        await ((IAsyncLifetime)unreachable).InitializeAsync();

        try
        {
            using var response = await unreachable.CreateClient().GetAsync("/api/v1/locations/autocomplete");

            await ShouldBeProblemAsync(response, HttpStatusCode.BadGateway);
        }
        finally
        {
            await ((IAsyncLifetime)unreachable).DisposeAsync();
        }
    }

    [Theory]
    [InlineData("Limits:RequestTimeout", "00:00:00")]
    [InlineData("Limits:MaxRequestBodySize", "0")]
    public void InvalidLimit_ShouldStopTheGateway(string key, string value)
    {
        using var invalid = new GatewayApiFactoryWith(new Dictionary<string, string> { [key] = value });

        var start = () => invalid.Services;

        start.Should().Throw<OptionsValidationException>()
            .Which.OptionsType.Should().Be<RequestLimitsOptions>();
    }

    internal static async Task ShouldBeProblemAsync(HttpResponseMessage response, HttpStatusCode status)
    {
        response.StatusCode.Should().Be(status);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem!.Status.Should().Be((int)status);
    }

    public sealed class SmallBodyGatewayFactory : GatewayApiFactory
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["Limits:MaxRequestBodySize"] = MaxRequestBodySize.ToString()
        };
    }

    // The location cluster points at a loopback port nothing listens on.
    private sealed class UnreachableLocationGatewayFactory : GatewayApiFactory
    {
        private static readonly string ClosedAddress = FindClosedAddress();

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            [$"services:{LocationApi}:http:0"] = ClosedAddress
        };

        private static string FindClosedAddress()
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();

            return $"http://127.0.0.1:{port}";
        }
    }

    // Validation runs before the gateway forwards anything, so this factory needs no running backends.
    private sealed class GatewayApiFactoryWith(IReadOnlyDictionary<string, string> settings) : GatewayApiFactory
    {
        protected override IReadOnlyDictionary<string, string> Settings => settings;
    }
}
