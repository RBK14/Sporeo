// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Net.Http.Headers;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Sporeo.Fixtures.Infrastructure.Integration.Http;

namespace Sporeo.Fixtures.Infrastructure.Integration.Tests.Http;

public sealed class RetryAfterCooldownHandlerTests
{
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(5);

    private readonly FakeTimeProvider _timeProvider = new(DateTimeOffset.UtcNow);

    [Fact]
    public async Task SendAsync_When429HasRetryAfterSeconds_ShouldExtendCooldownAndRetry()
    {
        var inner = new SequenceHandler(
            () => TooManyRequests(TimeSpan.FromSeconds(30)),
            Ok);
        var cooldown = new RetryAfterCooldown(_timeProvider);
        using var client = CreateClient(cooldown, waitForCooldown: true, inner);

        var send = client.GetAsync("resource");
        await AdvanceUntilCompletedAsync(send, TimeSpan.FromSeconds(30));

        using var response = await send;
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        inner.CallCount.Should().Be(2);
    }

    [Fact]
    public async Task SendAsync_When429HasRetryAfterDate_ShouldExtendCooldownFromDate()
    {
        var retryAt = _timeProvider.GetUtcNow().AddMinutes(3);
        var inner = new SequenceHandler(
            () => TooManyRequests(date: retryAt),
            Ok);
        var cooldown = new RetryAfterCooldown(_timeProvider);
        using var client = CreateClient(cooldown, waitForCooldown: true, inner);

        var send = client.GetAsync("resource");
        await AdvanceUntilCompletedAsync(send, TimeSpan.FromMinutes(3));

        using var response = await send;
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        inner.CallCount.Should().Be(2);
    }

    [Fact]
    public async Task SendAsync_When429HasNoRetryAfter_ShouldUseDefaultTwoMinutes()
    {
        var inner = new SequenceHandler(() => TooManyRequests(), Ok);
        var cooldown = new RetryAfterCooldown(_timeProvider);
        using var client = CreateClient(cooldown, waitForCooldown: true, inner);

        var send = client.GetAsync("resource");
        await AdvanceUntilCompletedAsync(send, RetryAfterCooldownHandler.DefaultRetryAfter);

        using var response = await send;
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task SendAsync_WhenRetryAfterExceedsMax_ShouldClampToFiveMinutes()
    {
        var inner = new SequenceHandler(() => TooManyRequests(TimeSpan.FromMinutes(30)));
        var cooldown = new RetryAfterCooldown(_timeProvider);
        using var client = CreateClient(cooldown, waitForCooldown: false, inner);

        using var response = await client.GetAsync("resource");

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        cooldown.Remaining.Should().Be(RetryAfterCooldownHandler.MaxRetryAfter);
    }

    [Fact]
    public async Task SendAsync_WhenRetriesExhausted_ShouldReturn429()
    {
        var inner = new SequenceHandler(
            () => TooManyRequests(TimeSpan.FromSeconds(10)),
            () => TooManyRequests(TimeSpan.FromSeconds(10)),
            () => TooManyRequests(TimeSpan.FromSeconds(10)));
        var cooldown = new RetryAfterCooldown(_timeProvider);
        using var client = CreateClient(cooldown, waitForCooldown: true, inner);

        var send = client.GetAsync("resource");
        await AdvanceUntilCompletedAsync(send, TimeSpan.FromSeconds(10));

        using var response = await send;
        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        inner.CallCount.Should().Be(RetryAfterCooldownHandler.MaxRetries + 1);
    }

    [Fact]
    public async Task SendAsync_WithoutWaiting_ShouldReturnSynthetic429WithoutCallingInner()
    {
        var cooldown = new RetryAfterCooldown(_timeProvider);
        cooldown.Extend(TimeSpan.FromMinutes(1));
        var inner = new SequenceHandler(Ok);
        using var client = CreateClient(cooldown, waitForCooldown: false, inner);

        using var response = await client.GetAsync("resource");

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter!.Delta.Should().Be(TimeSpan.FromMinutes(1));
        response.RequestMessage.Should().NotBeNull();
        inner.CallCount.Should().Be(0);
    }

    [Fact]
    public async Task SendAsync_SharedCooldown_ShouldBlockSecondClient()
    {
        var cooldown = new RetryAfterCooldown(_timeProvider);
        var firstInner = new SequenceHandler(() => TooManyRequests(TimeSpan.FromMinutes(1)));
        var secondInner = new SequenceHandler(Ok);
        using var firstClient = CreateClient(cooldown, waitForCooldown: false, firstInner);
        using var secondClient = CreateClient(cooldown, waitForCooldown: false, secondInner);

        using var first = await firstClient.GetAsync("resource");
        using var second = await secondClient.GetAsync("resource");

        first.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        second.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        secondInner.CallCount.Should().Be(0);
    }

    [Fact]
    public async Task SendAsync_WhenCancelledWhileWaiting_ShouldThrow()
    {
        var cooldown = new RetryAfterCooldown(_timeProvider);
        cooldown.Extend(TimeSpan.FromMinutes(5));
        var inner = new SequenceHandler(Ok);
        using var client = CreateClient(cooldown, waitForCooldown: true, inner);
        using var cts = new CancellationTokenSource();

        var send = client.GetAsync("resource", cts.Token);
        await Task.Delay(50);
        await cts.CancelAsync();

        var act = async () => await send;

        await act.Should().ThrowAsync<OperationCanceledException>();
        inner.CallCount.Should().Be(0);
    }

    [Fact]
    public void Extend_ShouldOnlyMoveBlockForward()
    {
        var cooldown = new RetryAfterCooldown(_timeProvider);
        cooldown.Extend(TimeSpan.FromMinutes(3));
        cooldown.Extend(TimeSpan.FromMinutes(1));

        cooldown.Remaining.Should().Be(TimeSpan.FromMinutes(3));
    }

    private HttpClient CreateClient(RetryAfterCooldown cooldown, bool waitForCooldown, HttpMessageHandler inner)
    {
        var handler = new RetryAfterCooldownHandler(
            cooldown,
            _timeProvider,
            waitForCooldown,
            NullLogger<RetryAfterCooldownHandler>.Instance)
        {
            InnerHandler = inner
        };

        return new HttpClient(handler) { BaseAddress = new Uri("https://thesportsdb.test/") };
    }

    private async Task AdvanceUntilCompletedAsync(Task task, TimeSpan step)
    {
        var deadline = DateTime.UtcNow + WaitTimeout;
        while (!task.IsCompleted)
        {
            if (DateTime.UtcNow >= deadline)
                throw new TimeoutException("Task did not complete while advancing fake time.");

            await Task.Delay(10);
            _timeProvider.Advance(step);
        }
    }

    private static HttpResponseMessage Ok() => new(HttpStatusCode.OK);

    private static HttpResponseMessage TooManyRequests(TimeSpan? delta = null, DateTimeOffset? date = null)
    {
        var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
        if (delta is not null)
            response.Headers.RetryAfter = new RetryConditionHeaderValue(delta.Value);
        else if (date is not null)
            response.Headers.RetryAfter = new RetryConditionHeaderValue(date.Value);
        return response;
    }

    private sealed class SequenceHandler(params Func<HttpResponseMessage>[] responses) : HttpMessageHandler
    {
        private int _index;

        public int CallCount => _index;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            if (_index >= responses.Length)
                throw new InvalidOperationException("Unexpected extra request.");

            return Task.FromResult(responses[_index++]());
        }
    }
}
