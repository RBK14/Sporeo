// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Sporeo.BuildingBlocks.Infrastructure.Http;
using Sporeo.Testing.Logging;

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
        await using var provider = BuildProvider(logs, Placement(placement), outcome);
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

        logs.Entries.Should().NotContain(entry => entry.Text.Contains(ApiKey, StringComparison.Ordinal));
        // One log from outside the handlers of the client remains; the one after the key is gone.
        var requestLogs = logs.Entries
            .Where(entry => entry.Category == $"System.Net.Http.HttpClient.{ClientName}.LogicalHandler")
            .ToArray();
        requestLogs.Should().NotBeEmpty();
        logs.Entries.Should().NotContain(entry => entry.Category == $"System.Net.Http.HttpClient.{ClientName}.ClientHandler");

        if (outcome == Outcome.TransportFailure)
        {
            requestLogs.Should().Contain(entry => entry.Level == LogLevel.Warning);
        }
        else
        {
            var status = outcome == Outcome.Success ? "200" : "500";
            requestLogs.Should().Contain(entry => entry.Message.Contains($"- {status}", StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task ClientWithApiKey_ShouldLeaveTheQueryOutOfTheLogs()
    {
        var logs = new CapturingLoggerProvider();
        await using var provider = BuildProvider(logs, ApiKeyPlacement.Header("X-Api-Key"), Outcome.Success);
        var client = provider.GetRequiredService<IHttpClientFactory>().CreateClient(ClientName);

        using var response = await client.GetAsync("https://api.example.test/v1/geocode?address=Warsaw");

        // The query may carry the data of a user, like the default logger of the factory it is left out.
        logs.Entries.Should().NotContain(entry => entry.Text.Contains("Warsaw", StringComparison.Ordinal));
        logs.Entries.Should().Contain(entry => entry.Message.Contains("https://api.example.test/v1/geocode?*", StringComparison.Ordinal));
    }

    private static ServiceProvider BuildProvider(CapturingLoggerProvider logs, ApiKeyPlacement placement, Outcome outcome)
    {
        var services = new ServiceCollection();
        services.AddLogging(logging => logging
            .SetMinimumLevel(LogLevel.Trace)
            .AddProvider(logs)
            // A rule of a single provider, such as Logging:Console:LogLevel:Default, overrides every rule without a
            // provider, so a log filter could not keep the key out.
            .AddFilter<CapturingLoggerProvider>(null, LogLevel.Trace));
        services.Configure<KeyOptions>(options => options.ApiKey = ApiKey);
        services.AddHttpClient(ClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new StubHandler(outcome))
            .AddApiKey<KeyOptions>(options => options.ApiKey, placement, "Provider");

        return services.BuildServiceProvider();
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
