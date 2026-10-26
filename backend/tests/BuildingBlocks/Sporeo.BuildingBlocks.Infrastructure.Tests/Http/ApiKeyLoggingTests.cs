using System.Net;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Infrastructure.Http;

namespace Sporeo.BuildingBlocks.Infrastructure.Tests.Http;

public sealed class ApiKeyLoggingTests
{
    private const string ClientName = "provider";
    private const string ApiKey = "super-secret-key";

    public enum Outcome
    {
        Success,
        ServerError,
        TransportFailure
    }

    public static TheoryData<string, Outcome> Cases()
    {
        var data = new TheoryData<string, Outcome>();
        foreach (var placement in new[] { "path", "query", "header" })
        {
            foreach (var outcome in Enum.GetValues<Outcome>())
            {
                data.Add(placement, outcome);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task ClientWithApiKey_ShouldNeverLogTheKey(string placement, Outcome outcome)
    {
        var logs = new CapturingLoggerProvider();
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(logs));
        services.Configure<KeyOptions>(options => options.ApiKey = ApiKey);
        services.AddHttpClient(ClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new StubHandler(outcome))
            .AddApiKey<KeyOptions>(options => options.ApiKey, Placement(placement), "Provider");
        await using var provider = services.BuildServiceProvider();
        var client = provider.GetRequiredService<IHttpClientFactory>().CreateClient(ClientName);

        var send = () => client.GetAsync($"https://api.example.test/v1/{ApiKeyPlacement.DefaultPathPlaceholder}/items");

        if (outcome == Outcome.TransportFailure)
        {
            await send.Should().ThrowAsync<HttpRequestException>();
        }
        else
        {
            using var response = await send();
        }

        logs.Entries.Should().NotContain(entry => entry.Message.Contains(ApiKey, StringComparison.Ordinal));
        // The log outside the handlers of the client remains; only the one after the key is turned off.
        logs.Entries.Should().Contain(entry => entry.Category == $"System.Net.Http.HttpClient.{ClientName}.LogicalHandler");
        logs.Entries.Should().NotContain(entry => entry.Category == $"System.Net.Http.HttpClient.{ClientName}.ClientHandler");
    }

    private static ApiKeyPlacement Placement(string placement) => placement switch
    {
        "path" => ApiKeyPlacement.PathPlaceholder(),
        "query" => ApiKeyPlacement.QueryParameter("key"),
        "header" => ApiKeyPlacement.Header("X-Api-Key"),
        _ => throw new ArgumentOutOfRangeException(nameof(placement), placement, null)
    };

    public sealed class KeyOptions
    {
        public string ApiKey { get; set; } = string.Empty;
    }

    private sealed class StubHandler(Outcome outcome) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            outcome switch
            {
                Outcome.Success => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)),
                Outcome.ServerError => Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)),
                _ => throw new HttpRequestException("Connection refused.")
            };
    }
}
