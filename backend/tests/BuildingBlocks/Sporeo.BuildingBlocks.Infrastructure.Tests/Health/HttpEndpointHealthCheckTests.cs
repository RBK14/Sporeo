// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Time.Testing;
using Sporeo.BuildingBlocks.Infrastructure.Health;
using Sporeo.BuildingBlocks.Infrastructure.Tests.Http;

namespace Sporeo.BuildingBlocks.Infrastructure.Tests.Health;

public sealed class HttpEndpointHealthCheckTests
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(5);
    private static readonly Uri Endpoint = new("https://upstream.example/status");

    private readonly FakeTimeProvider _timeProvider = new(DateTimeOffset.UtcNow);

    [Fact]
    public async Task CheckHealthAsync_WithSuccessStatus_ReturnsHealthy()
    {
        var handler = RecordingHandler.Status(HttpStatusCode.OK);
        var sut = CreateSut(handler);

        var result = await CheckAsync(sut);

        result.Status.Should().Be(HealthStatus.Healthy);
        result.Description.Should().Be("Upstream is reachable.");
        result.Data.Should().ContainKey("checkedAt");
        handler.RequestUris.Should().ContainSingle().Which.Should().Be(Endpoint);
    }

    [Fact]
    public async Task CheckHealthAsync_WithErrorStatus_ReturnsDegradedWithStatusCode()
    {
        var sut = CreateSut(RecordingHandler.Status(HttpStatusCode.ServiceUnavailable));

        var result = await CheckAsync(sut);

        result.Status.Should().Be(HealthStatus.Degraded);
        result.Description.Should().Be("Upstream returned 503.");
    }

    [Fact]
    public async Task CheckHealthAsync_WhenRequestThrows_ReturnsDegradedWithException()
    {
        var sut = CreateSut(new RecordingHandler(_ => throw new HttpRequestException("connection refused")));

        var result = await CheckAsync(sut);

        result.Status.Should().Be(HealthStatus.Degraded);
        result.Description.Should().Be("Upstream is unreachable.");
        result.Exception.Should().BeOfType<HttpRequestException>();
    }

    [Fact]
    public async Task CheckHealthAsync_WithinCacheDuration_ReusesResultWithoutRequest()
    {
        var handler = RecordingHandler.Status(HttpStatusCode.OK);
        var sut = CreateSut(handler);

        await CheckAsync(sut);
        _timeProvider.Advance(CacheDuration - TimeSpan.FromSeconds(1));
        await CheckAsync(sut);

        handler.CallCount.Should().Be(1);

        _timeProvider.Advance(TimeSpan.FromSeconds(1));
        await CheckAsync(sut);

        handler.CallCount.Should().Be(2);
    }

    [Fact]
    public async Task CheckHealthAsync_WithDegradedResult_CachesItToo()
    {
        var handler = RecordingHandler.Status(HttpStatusCode.ServiceUnavailable);
        var sut = CreateSut(handler);

        await CheckAsync(sut);
        var second = await CheckAsync(sut);

        second.Status.Should().Be(HealthStatus.Degraded);
        handler.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task CheckHealthAsync_WithConcurrentCalls_SendsOneRequest()
    {
        var handler = new GatedHandler();
        var sut = CreateSut(handler);

        var first = CheckAsync(sut);
        var second = CheckAsync(sut);
        handler.Release();

        var results = await Task.WhenAll(first, second).WaitAsync(WaitTimeout);

        results.Should().OnlyContain(result => result.Status == HealthStatus.Healthy);
        handler.CallCount.Should().Be(1);
    }

    [Fact]
    public async Task CheckHealthAsync_WhenOneCallerCancels_OtherCallerStillGetsResult()
    {
        var handler = new GatedHandler();
        var sut = CreateSut(handler);
        using var cancellation = new CancellationTokenSource();

        var canceled = CheckAsync(sut, cancellation.Token);
        var other = CheckAsync(sut);

        await cancellation.CancelAsync();
        await canceled.Invoking(task => task.WaitAsync(WaitTimeout))
            .Should().ThrowAsync<OperationCanceledException>();

        handler.Release();
        var result = await other.WaitAsync(WaitTimeout);

        result.Status.Should().Be(HealthStatus.Healthy);
        handler.CallCount.Should().Be(1);
    }

    private static Task<HealthCheckResult> CheckAsync(
        HttpEndpointHealthCheck sut,
        CancellationToken cancellationToken = default) =>
        sut.CheckHealthAsync(new HealthCheckContext(), cancellationToken);

    private HttpEndpointHealthCheck CreateSut(HttpMessageHandler handler) =>
        new(new StubHttpClientFactory(handler), _timeProvider, "upstream", "Upstream", () => Endpoint, CacheDuration);

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class GatedHandler : HttpMessageHandler
    {
        private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _callCount;

        public int CallCount => Volatile.Read(ref _callCount);

        public void Release() => _gate.TrySetResult();

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _callCount);
            await _gate.Task;

            return new HttpResponseMessage(HttpStatusCode.OK);
        }
    }
}
