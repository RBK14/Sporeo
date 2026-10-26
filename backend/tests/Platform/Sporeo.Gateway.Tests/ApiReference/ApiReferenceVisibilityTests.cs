using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Sporeo.Gateway.ApiReference;
using Sporeo.Gateway.Tests.Infrastructure;

namespace Sporeo.Gateway.Tests.ApiReference;

public sealed class ApiReferenceVisibilityTests
{
    public sealed class Disabled(Disabled.Factory factory) : IClassFixture<Disabled.Factory>
    {
        [Theory]
        [InlineData("/scalar")]
        [InlineData("/scalar/identity")]
        [InlineData("/openapi/identity.json")]
        [InlineData("/openapi/fixtures.json")]
        [InlineData("/openapi/gateway.json")]
        public async Task Reference_ShouldReturnNotFoundWithoutReachingAnyService(string path)
        {
            using var response = await factory.CreateClient().GetAsync(path);

            await response.ShouldBeProblemAsync(HttpStatusCode.NotFound, "Gateway.RouteNotFound");
            factory.ReceivedRequests.Should().BeEmpty();
        }

        public sealed class Factory : GatewayApiFactory
        {
            protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
            {
                ["ApiReference:Enabled"] = "false"
            };
        }
    }

    public sealed class RequiringAuthorization(RequiringAuthorization.Factory factory)
        : IClassFixture<RequiringAuthorization.Factory>
    {
        [Theory]
        [InlineData("/scalar")]
        [InlineData("/openapi/identity.json")]
        [InlineData("/openapi/gateway.json")]
        public async Task Reference_ShouldBeUnauthorizedWithoutTokenAndNotReachTheService(string path)
        {
            using var response = await factory.CreateClient().GetAsync(path);

            await response.ShouldBeProblemAsync(HttpStatusCode.Unauthorized, "Auth.Unauthorized");
            factory.ReceivedRequests.Should().BeEmpty();
        }

        [Fact]
        public async Task Reference_ShouldBeServedToASignedInUser()
        {
            var client = factory.CreateClient(factory.Tokens.User());

            // /scalar redirects to /scalar/, and HttpClient drops the Authorization header when it follows a redirect.
            using var reference = await client.GetAsync("/scalar/");
            var echo = await client.GetFromJsonAsync<EchoResponse>("/openapi/identity.json");

            reference.StatusCode.Should().Be(HttpStatusCode.OK);
            echo!.Path.Should().Be("/openapi/v1.json");
        }

        public sealed class Factory : GatewayApiFactory
        {
            protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
            {
                ["ApiReference:RequireAuthorization"] = "true"
            };
        }
    }

    public sealed class InvalidOptions
    {
        [Theory]
        [InlineData("ApiReference:Title", "")]
        [InlineData("ApiReference:SecuritySchemeName", "")]
        [InlineData("ApiReference:Documents:0:Name", "")]
        [InlineData("ApiReference:Documents:0:Name", "Identity")]
        [InlineData("ApiReference:Documents:0:Name", "identity/v1")]
        [InlineData("ApiReference:Documents:0:Name", "fixtures")]
        [InlineData("ApiReference:Documents:0:Title", "")]
        [InlineData("ApiReference:Documents:0:ClusterId", "")]
        [InlineData("ApiReference:Documents:0:ClusterId", "missing")]
        public void InvalidSetting_ShouldStopTheGateway(string key, string value)
        {
            // "fixtures" for the first document repeats the name of the second one. "missing" is a cluster the
            // ReverseProxy section does not define, which YARP itself would answer with 503.
            using var invalid = new ConfiguredGatewayApiFactory(new Dictionary<string, string> { [key] = value });

            var start = () => invalid.Services;

            start.Should().Throw<OptionsValidationException>()
                .Which.OptionsType.Should().Be<ApiReferenceOptions>();
        }
    }
}
