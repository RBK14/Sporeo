using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Sporeo.Location.Api.Tests.Cors;

// Browsers reach the backend only through the gateway, which alone answers CORS, also in Development.
public sealed class NoCorsTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public NoCorsTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Development);
            builder.UseSetting("ConnectionStrings:location-db", "Server=127.0.0.1,1433;Database=Location;User ID=sa;Password=placeholder;TrustServerCertificate=true");
            builder.UseSetting("ConnectionStrings:redis", "localhost:6379");
            builder.UseSetting("ConnectionStrings:rabbitmq", "amqp://guest:guest@localhost:5672");
            builder.UseSetting("Geocoding:Google:ApiKey", "google-test-key");
            builder.UseSetting("Search:Google:ApiKey", "places-test-key");
            builder.ConfigureTestServices(services => services.RemoveAll<IHostedService>());
        });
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
