using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

namespace Sporeo.Location.Api.Tests.Cors;

// Browsers reach the backend only through the gateway, which alone answers CORS, also in Development.
public sealed class NoCorsTests : IClassFixture<LocationApiFactory>
{
    private readonly WebApplicationFactory<Program> _factory;

    public NoCorsTests(LocationApiFactory factory)
    {
        _factory = factory.WithWebHostBuilder(builder => builder.UseEnvironment(Environments.Development));
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("OPTIONS")]
    public async Task RequestFromABrowser_ShouldGetNoCorsHeaders(string method)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), "/alive");
        request.Headers.Add("Origin", "http://localhost:5173");
        request.Headers.Add("Access-Control-Request-Method", "GET");

        using var response = await _factory.CreateClient().SendAsync(request);

        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }
}
