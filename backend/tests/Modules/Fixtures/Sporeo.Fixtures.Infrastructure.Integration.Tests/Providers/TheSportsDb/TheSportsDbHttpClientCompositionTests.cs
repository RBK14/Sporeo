// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.RateLimiting;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sporeo.Fixtures.Infrastructure.Integration;
using Sporeo.Fixtures.Infrastructure.Integration.Configuration;
using Sporeo.Fixtures.Infrastructure.Integration.Http;
using Sporeo.Fixtures.Infrastructure.Integration.Providers.TheSportsDb;
using Sporeo.Testing.Logging;

namespace Sporeo.Fixtures.Infrastructure.Integration.Tests.Providers.TheSportsDb;

public sealed class TheSportsDbHttpClientCompositionTests
{
    private const int RequestsPerMinute = 10;

    [Fact]
    public async Task TheSportsDbApi_ShouldSendKeyInPathAndTakeATokenForEveryAttemptIncludingRetries()
    {
        var requestUris = new List<Uri>();
        var responses = new Queue<HttpStatusCode>([HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK]);
        var handler = new StubHandler(request =>
        {
            requestUris.Add(request.RequestUri!);
            return new HttpResponseMessage(responses.Dequeue())
            {
                Content = new StringContent("""{"events":[]}""", Encoding.UTF8, "application/json")
            };
        });

        var limiterOptions = DependencyInjection.CreateRateLimiterOptions(new TheSportsDbOptions
        {
            RequestsPerMinute = RequestsPerMinute
        });
        limiterOptions.AutoReplenishment = false;
        limiterOptions.ReplenishmentPeriod = TimeSpan.FromMilliseconds(50);
        using var rateLimiter = new TokenBucketRateLimiter(limiterOptions);

        var services = CreateServices();
        services.AddKeyedSingleton<RateLimiter>(nameof(TheSportsDbApi), rateLimiter);
        services.AddHttpClient<TheSportsDbApi>().ConfigurePrimaryHttpMessageHandler(() => handler);
        await using var provider = services.BuildServiceProvider();

        var fetch = provider.GetRequiredService<TheSportsDbApi>()
            .FetchAsync<TheSportsDbEventsResponse>("eventspastleague.php?id=4328", CancellationToken.None);

        // First attempt took the only token; the 503 retry waits for a replenishment.
        await WaitUntilAsync(() => rateLimiter.GetStatistics()!.CurrentQueuedCount == 1);
        await Task.Delay(limiterOptions.ReplenishmentPeriod + TimeSpan.FromMilliseconds(20));
        rateLimiter.TryReplenish().Should().BeTrue();

        var result = await fetch.WaitAsync(TimeSpan.FromSeconds(5));

        result.IsSuccess.Should().BeTrue();
        requestUris.Should().HaveCount(2);
        requestUris.Should().OnlyContain(uri =>
            uri.AbsolutePath == "/api/v1/json/test-key/eventspastleague.php");
        rateLimiter.GetStatistics()!.TotalSuccessfulLeases.Should().Be(2);
    }

    [Fact]
    public async Task TheSportsDbApi_WhenWaitingForATokenLongerThanTheAttemptTimeout_ShouldStillSendTheRequest()
    {
        var callCount = 0;
        var handler = new StubHandler(_ =>
        {
            Interlocked.Increment(ref callCount);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"events":[]}""", Encoding.UTF8, "application/json")
            };
        });

        // One permit held by the test stands in for an empty token bucket.
        using var rateLimiter = new ConcurrencyLimiter(new ConcurrencyLimiterOptions { PermitLimit = 1, QueueLimit = 1 });
        var heldPermit = await rateLimiter.AcquireAsync();

        var services = CreateServices();
        services.AddKeyedSingleton<RateLimiter>(nameof(TheSportsDbApi), rateLimiter);
        services.AddHttpClient<TheSportsDbApi>().ConfigurePrimaryHttpMessageHandler(() => handler);
        await using var provider = services.BuildServiceProvider();

        var fetch = provider.GetRequiredService<TheSportsDbApi>()
            .FetchAsync<TheSportsDbEventsResponse>("eventspastleague.php?id=4328", CancellationToken.None);

        // Longer than the 5 second attempt timeout, shorter than the 90 second total timeout.
        await Task.Delay(TimeSpan.FromSeconds(6));
        callCount.Should().Be(0, "the request is still waiting for a token");
        heldPermit.Dispose();

        var result = await fetch.WaitAsync(TimeSpan.FromSeconds(10));

        result.IsSuccess.Should().BeTrue();
        callCount.Should().Be(1);
    }

    [Fact]
    public async Task TheSportsDbApi_ShouldNotRetry429ThroughPolly()
    {
        var callCount = 0;
        var handler = new StubHandler(_ =>
        {
            Interlocked.Increment(ref callCount);
            var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            // Minimum clamp is 1 s. Use the real clock so Polly timeouts (also on TimeProvider) are not burned
            // by FakeTimeProvider.Advance; wall wait is MaxRetries seconds.
            response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(1));
            return response;
        });

        // High RPM so cooldown retries are not blocked waiting for the smoothed token bucket.
        var services = CreateServices(requestsPerMinute: 1000);
        services.AddHttpClient<TheSportsDbApi>().ConfigurePrimaryHttpMessageHandler(() => handler);
        await using var provider = services.BuildServiceProvider();

        var result = await provider.GetRequiredService<TheSportsDbApi>()
            .FetchAsync<TheSportsDbEventsResponse>("eventspastleague.php?id=4328", CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("ExternalFixtures.RateLimited");
        // Cooldown handler: 1 initial + MaxRetries; Polly must not add further attempts.
        callCount.Should().Be(RetryAfterCooldownHandler.MaxRetries + 1);
    }

    [Fact]
    public async Task TheSportsDbApi_When429_ShouldWaitOutTheCooldownWithoutLoggingTheApiKey()
    {
        var responses = new Queue<HttpStatusCode>([HttpStatusCode.TooManyRequests, HttpStatusCode.OK]);
        var handler = new StubHandler(_ =>
        {
            var response = new HttpResponseMessage(responses.Dequeue())
            {
                Content = new StringContent("""{"events":[]}""", Encoding.UTF8, "application/json")
            };
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(1));
            return response;
        });

        var logs = new CapturingLoggerProvider();
        var services = CreateServices(requestsPerMinute: 1000);
        services.AddLogging(logging => logging
            .SetMinimumLevel(LogLevel.Trace)
            .AddProvider(logs)
            .AddFilter<CapturingLoggerProvider>(null, LogLevel.Trace));
        services.AddHttpClient<TheSportsDbApi>().ConfigurePrimaryHttpMessageHandler(() => handler);
        await using var provider = services.BuildServiceProvider();

        var result = await provider.GetRequiredService<TheSportsDbApi>()
            .FetchAsync<TheSportsDbEventsResponse>("eventspastleague.php?id=4328", CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        // The cooldown handler logs after the key handler has written the key into the same request.
        logs.Messages.Should().Contain(message => message.Contains("returned 429", StringComparison.Ordinal))
            .And.NotContain(message => message.Contains("test-key", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TheSportsDbApi_When503HasRetryAfter_ShouldRetryWithBackoffNotHeaderDelay()
    {
        var requestTimes = new List<DateTimeOffset>();
        var responses = new Queue<HttpStatusCode>([HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK]);
        var handler = new StubHandler(_ =>
        {
            requestTimes.Add(DateTimeOffset.UtcNow);
            var response = new HttpResponseMessage(responses.Dequeue())
            {
                Content = new StringContent("""{"events":[]}""", Encoding.UTF8, "application/json")
            };
            if (response.StatusCode == HttpStatusCode.ServiceUnavailable)
                response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(60));
            return response;
        });

        var services = CreateServices();
        services.AddHttpClient<TheSportsDbApi>().ConfigurePrimaryHttpMessageHandler(() => handler);
        await using var provider = services.BuildServiceProvider();

        var stopwatch = Stopwatch.StartNew();
        var result = await provider.GetRequiredService<TheSportsDbApi>()
            .FetchAsync<TheSportsDbEventsResponse>("eventspastleague.php?id=4328", CancellationToken.None);
        stopwatch.Stop();

        result.IsSuccess.Should().BeTrue();
        requestTimes.Should().HaveCount(2);
        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(10),
            "ShouldRetryAfterHeader is false, so Polly uses backoff (~1 s), not the 60 s header");
    }

    [Fact]
    public void CreateRateLimiterOptions_ShouldExposeOneTokenEveryMinuteDividedByRpm()
    {
        var options = DependencyInjection.CreateRateLimiterOptions(new TheSportsDbOptions { RequestsPerMinute = 9 });

        options.TokenLimit.Should().Be(1);
        options.TokensPerPeriod.Should().Be(1);
        options.ReplenishmentPeriod.Should().Be(TimeSpan.FromMinutes(1) / 9);
        options.QueueLimit.Should().Be(1000);
        options.QueueProcessingOrder.Should().Be(QueueProcessingOrder.OldestFirst);
    }

    [Fact]
    public async Task CreateRateLimiterOptions_AfterIdleReplenishments_ShouldStillExposeAtMostOneToken()
    {
        var options = DependencyInjection.CreateRateLimiterOptions(new TheSportsDbOptions { RequestsPerMinute = 9 });
        options.AutoReplenishment = false;
        // TryReplenish still honors ReplenishmentPeriod against the wall clock.
        options.ReplenishmentPeriod = TimeSpan.FromMilliseconds(1);
        using var rateLimiter = new TokenBucketRateLimiter(options);

        using (var initial = await rateLimiter.AcquireAsync())
            initial.IsAcquired.Should().BeTrue();

        for (var i = 0; i < 20; i++)
        {
            await Task.Delay(2);
            rateLimiter.TryReplenish();
        }

        rateLimiter.GetStatistics()!.CurrentAvailablePermits.Should().Be(1);

        using var first = await rateLimiter.AcquireAsync();
        first.IsAcquired.Should().BeTrue();
        rateLimiter.GetStatistics()!.CurrentAvailablePermits.Should().Be(0);

        var second = rateLimiter.AcquireAsync().AsTask();
        second.IsCompleted.Should().BeFalse();

        await Task.Delay(2);
        rateLimiter.TryReplenish().Should().BeTrue();
        using var secondLease = await second.WaitAsync(TimeSpan.FromSeconds(2));
        secondLease.IsAcquired.Should().BeTrue();
    }

    [Fact]
    public void TheSportsDbOptions_WithoutRequestsPerMinute_ShouldDefaultToNine()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ExternalProviders:TheSportsDb:BaseUrl"] = "https://www.thesportsdb.com/api/v1/json/",
                ["ExternalProviders:TheSportsDb:ApiKey"] = "test-key"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTheSportsDb(configuration);
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IOptions<TheSportsDbOptions>>().Value.RequestsPerMinute.Should().Be(9);
    }

    private static IServiceCollection CreateServices(int requestsPerMinute = RequestsPerMinute)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ExternalProviders:TheSportsDb:BaseUrl"] = "https://www.thesportsdb.com/api/v1/json/",
                ["ExternalProviders:TheSportsDb:ApiKey"] = "test-key",
                ["ExternalProviders:TheSportsDb:RequestsPerMinute"] = requestsPerMinute.ToString()
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTheSportsDb(configuration);

        return services;
    }

    private static async Task WaitUntilAsync(Func<bool> condition, TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(5));
        while (!condition())
        {
            if (DateTime.UtcNow >= deadline)
                throw new TimeoutException("Condition was not met in time.");
            await Task.Delay(10);
        }
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> factory) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(factory(request));
    }
}
