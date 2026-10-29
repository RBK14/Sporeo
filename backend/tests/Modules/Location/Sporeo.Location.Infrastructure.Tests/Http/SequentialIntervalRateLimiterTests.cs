using System.Threading.RateLimiting;
using FluentAssertions;
using Microsoft.Extensions.Time.Testing;
using Sporeo.Location.Infrastructure.Http;

namespace Sporeo.Location.Infrastructure.Tests.Http;

public sealed class SequentialIntervalRateLimiterTests
{
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(5);

    private readonly FakeTimeProvider _timeProvider = new(DateTimeOffset.UtcNow);

    [Fact]
    public async Task AcquireAsync_EnforcesMinimumIntervalBetweenPermits()
    {
        using var limiter = CreateLimiter();

        using (var first = await limiter.AcquireAsync())
            first.IsAcquired.Should().BeTrue();

        var second = limiter.AcquireAsync().AsTask();
        second.IsCompleted.Should().BeFalse();

        _timeProvider.Advance(TimeSpan.FromMilliseconds(999));
        second.IsCompleted.Should().BeFalse();

        _timeProvider.Advance(TimeSpan.FromMilliseconds(1));
        using var secondLease = await second.WaitAsync(WaitTimeout);
        secondLease.IsAcquired.Should().BeTrue();
    }

    [Fact]
    public async Task AcquireAsync_HoldsPermitUntilLeaseDisposed()
    {
        using var limiter = CreateLimiter();

        var first = await limiter.AcquireAsync();
        var second = limiter.AcquireAsync().AsTask();

        _timeProvider.Advance(TimeSpan.FromSeconds(5));
        second.IsCompleted.Should().BeFalse("the first permit is still held");

        first.Dispose();

        using var secondLease = await second.WaitAsync(WaitTimeout);
        secondLease.IsAcquired.Should().BeTrue();
    }

    [Fact]
    public async Task AcquireAsync_ServesWaitersInFifoOrder()
    {
        using var limiter = CreateLimiter();
        var order = new List<int>();

        var first = await limiter.AcquireAsync();
        var waiters = Enumerable.Range(1, 3)
            .Select(async index =>
            {
                var lease = await limiter.AcquireAsync();
                lock (order)
                    order.Add(index);
                return lease;
            })
            .ToList();

        first.Dispose();
        for (var released = 0; released < waiters.Count; released++)
        {
            _timeProvider.Advance(TimeSpan.FromSeconds(1));
            var lease = await waiters[released].WaitAsync(WaitTimeout);
            lease.Dispose();
        }

        order.Should().Equal(1, 2, 3);
    }

    [Fact]
    public async Task AcquireAsync_WhenQueueIsFull_ReturnsFailedLeaseImmediately()
    {
        using var limiter = CreateLimiter(queueLimit: 1);

        using var first = await limiter.AcquireAsync();
        var queued = limiter.AcquireAsync().AsTask();

        using var rejected = await limiter.AcquireAsync().AsTask().WaitAsync(WaitTimeout);

        rejected.IsAcquired.Should().BeFalse();
        queued.IsCompleted.Should().BeFalse();
        limiter.GetStatistics()!.TotalFailedLeases.Should().Be(1);
    }

    [Fact]
    public async Task AcquireAsync_WhenCanceled_RemovesWaiterFromQueue()
    {
        using var limiter = CreateLimiter(queueLimit: 1);
        using var cancellation = new CancellationTokenSource();

        var first = await limiter.AcquireAsync();
        var canceled = limiter.AcquireAsync(1, cancellation.Token).AsTask();

        await cancellation.CancelAsync();

        await canceled.Invoking(task => task.WaitAsync(WaitTimeout))
            .Should().ThrowAsync<OperationCanceledException>();
        limiter.GetStatistics()!.CurrentQueuedCount.Should().Be(0);

        var next = limiter.AcquireAsync().AsTask();
        first.Dispose();
        _timeProvider.Advance(TimeSpan.FromSeconds(1));

        using var nextLease = await next.WaitAsync(WaitTimeout);
        nextLease.IsAcquired.Should().BeTrue();
    }

    [Fact]
    public void AttemptAcquire_WhenPermitIsHeldOrIntervalNotElapsed_FailsWithoutWaiting()
    {
        using var limiter = CreateLimiter();

        var first = limiter.AttemptAcquire();
        first.IsAcquired.Should().BeTrue();

        limiter.AttemptAcquire().IsAcquired.Should().BeFalse("the permit is held");

        first.Dispose();
        limiter.AttemptAcquire().IsAcquired.Should().BeFalse("the interval has not elapsed");

        _timeProvider.Advance(TimeSpan.FromSeconds(1));
        using var next = limiter.AttemptAcquire();
        next.IsAcquired.Should().BeTrue();
    }

    [Fact]
    public async Task Dispose_FailsQueuedWaiters()
    {
        var limiter = CreateLimiter();

        using var first = await limiter.AcquireAsync();
        var queued = limiter.AcquireAsync().AsTask();

        limiter.Dispose();

        await queued.Invoking(task => task.WaitAsync(WaitTimeout))
            .Should().ThrowAsync<ObjectDisposedException>();
    }

    private SequentialIntervalRateLimiter CreateLimiter(int queueLimit = 10) =>
        new(
            new SequentialIntervalRateLimiterOptions
            {
                MinInterval = TimeSpan.FromSeconds(1),
                QueueLimit = queueLimit
            },
            _timeProvider);
}
