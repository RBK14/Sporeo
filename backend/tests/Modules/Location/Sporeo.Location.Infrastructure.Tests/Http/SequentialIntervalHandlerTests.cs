// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;
using System.Threading.Channels;
using FluentAssertions;
using Microsoft.Extensions.Time.Testing;
using Sporeo.Location.Infrastructure.Http;

namespace Sporeo.Location.Infrastructure.Tests.Http;

// Time is always advanced before an in-flight response is released, so a released waiter never arms
// a delay timer after the clock has moved: every test is deterministic on FakeTimeProvider.
public sealed class SequentialIntervalHandlerTests
{
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan MinInterval = TimeSpan.FromSeconds(1);

    private readonly FakeTimeProvider _timeProvider = new(DateTimeOffset.UtcNow);
    private readonly PendingHandler _inner = new();

    [Fact]
    public async Task SendAsync_ShouldWaitMinimumIntervalSincePreviousSend()
    {
        using var invoker = CreateInvoker();

        var first = Send(invoker, "first");
        (await _inner.NextAsync()).Complete();
        await first;

        var second = Send(invoker, "second");
        _timeProvider.Advance(MinInterval - TimeSpan.FromMilliseconds(1));
        _inner.StartedCount.Should().Be(1);

        _timeProvider.Advance(TimeSpan.FromMilliseconds(1));
        (await _inner.NextAsync()).Path.Should().Be("/second");
    }

    [Fact]
    public async Task SendAsync_ShouldHoldGateUntilResponseArrives()
    {
        using var invoker = CreateInvoker();

        _ = Send(invoker, "first");
        var inFlight = await _inner.NextAsync();
        var second = Send(invoker, "second");

        _timeProvider.Advance(TimeSpan.FromSeconds(5));
        _inner.StartedCount.Should().Be(1, "the first request is still in flight");

        inFlight.Complete();
        (await _inner.NextAsync()).Path.Should().Be("/second");
    }

    [Fact]
    public async Task SendAsync_ShouldServeWaitersInArrivalOrder()
    {
        using var invoker = CreateInvoker();

        _ = Send(invoker, "0");
        var inFlight = await _inner.NextAsync();
        for (var index = 1; index <= 3; index++)
            _ = Send(invoker, index.ToString());

        var order = new List<string>();
        for (var index = 1; index <= 3; index++)
        {
            _timeProvider.Advance(MinInterval);
            inFlight.Complete();
            inFlight = await _inner.NextAsync();
            order.Add(inFlight.Path);
        }

        order.Should().Equal("/1", "/2", "/3");
    }

    [Fact]
    public async Task SendAsync_WhenQueueIsFull_ShouldReturn429WithoutSending()
    {
        using var invoker = CreateInvoker(queueLimit: 1);

        _ = Send(invoker, "first");
        await _inner.NextAsync();
        var queued = Send(invoker, "queued");

        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.example.test/rejected");
        using var rejected = await invoker.SendAsync(request, CancellationToken.None).WaitAsync(WaitTimeout);

        rejected.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        rejected.RequestMessage.Should().BeSameAs(request);
        queued.IsCompleted.Should().BeFalse();
        _inner.StartedCount.Should().Be(1);
    }

    [Fact]
    public async Task SendAsync_WhenCanceledWhileWaiting_ShouldThrowAndFreeQueueSlot()
    {
        using var invoker = CreateInvoker(queueLimit: 1);
        using var cancellation = new CancellationTokenSource();

        _ = Send(invoker, "first");
        var inFlight = await _inner.NextAsync();
        var canceled = Send(invoker, "canceled", cancellation.Token);

        await cancellation.CancelAsync();
        await canceled.Invoking(task => task.WaitAsync(WaitTimeout))
            .Should().ThrowAsync<OperationCanceledException>();

        var next = Send(invoker, "next");
        next.IsCompleted.Should().BeFalse("the canceled waiter freed its queue slot");

        _timeProvider.Advance(MinInterval);
        inFlight.Complete();
        (await _inner.NextAsync()).Path.Should().Be("/next");
    }

    private HttpMessageInvoker CreateInvoker(int queueLimit = 10) =>
        new(new SequentialIntervalHandler(new SequentialIntervalHandler.Gate(MinInterval, queueLimit, _timeProvider))
        {
            InnerHandler = _inner
        });

    private static Task<HttpResponseMessage> Send(
        HttpMessageInvoker invoker,
        string path,
        CancellationToken cancellationToken = default) =>
        invoker.SendAsync(new HttpRequestMessage(HttpMethod.Get, $"https://api.example.test/{path}"), cancellationToken);

    /// <summary>
    /// Records every request that reaches the provider and keeps it in flight until the test completes it.
    /// </summary>
    private sealed class PendingHandler : HttpMessageHandler
    {
        private readonly Channel<Call> _started = Channel.CreateUnbounded<Call>();
        private int _startedCount;

        public int StartedCount => Volatile.Read(ref _startedCount);

        public async Task<Call> NextAsync() =>
            await _started.Reader.ReadAsync().AsTask().WaitAsync(WaitTimeout);

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var call = new Call(request.RequestUri!.AbsolutePath);
            Interlocked.Increment(ref _startedCount);
            _started.Writer.TryWrite(call);
            return call.Response.Task;
        }
    }

    private sealed record Call(string Path)
    {
        public TaskCompletionSource<HttpResponseMessage> Response { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Complete() => Response.SetResult(new HttpResponseMessage(HttpStatusCode.OK));
    }
}
