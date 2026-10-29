using System.Threading.RateLimiting;

namespace Sporeo.Location.Infrastructure.Http;

/// <summary>
/// Options for <see cref="SequentialIntervalRateLimiter"/>.
/// </summary>
internal sealed class SequentialIntervalRateLimiterOptions
{
    /// <summary>
    /// Gets the minimum time between two granted permits, measured from the moment each permit is granted.
    /// </summary>
    public required TimeSpan MinInterval { get; init; }

    /// <summary>
    /// Gets how many callers may wait for a permit. Further callers get a failed lease immediately.
    /// </summary>
    public required int QueueLimit { get; init; }
}

/// <summary>
/// Grants one permit at a time, holds it until the lease is disposed (for the duration of the request), and enforces
/// at least <see cref="SequentialIntervalRateLimiterOptions.MinInterval"/> between grants — for providers that forbid
/// parallel requests and require a fixed pause between them (for example Nominatim).
/// </summary>
/// <remarks>
/// Unlike <see cref="TokenBucketRateLimiter"/>, which replenishes on fixed clock ticks and can therefore grant two
/// permits milliseconds apart around a tick, the interval here is measured from the previous grant.
/// Waiters are served in FIFO order. Time is read from <see cref="TimeProvider"/>, so the limiter is testable.
/// </remarks>
internal sealed class SequentialIntervalRateLimiter : RateLimiter
{
    private static readonly RateLimitLease FailedLease = new Lease(null, isAcquired: false);
    private static readonly RateLimitLease EmptySuccessfulLease = new Lease(null, isAcquired: true);

    private readonly object _lock = new();
    private readonly LinkedList<Waiter> _queue = new();
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _minInterval;
    private readonly int _queueLimit;
    private readonly ITimer _timer;

    private bool _permitHeld;
    private long _nextAllowedTimestamp;
    private long _idleSinceTimestamp;
    private long _successfulLeasesCount;
    private long _failedLeasesCount;
    private bool _disposed;

    /// <summary>
    /// Creates the limiter.
    /// </summary>
    /// <param name="options">The interval and queue limit.</param>
    /// <param name="timeProvider">The clock used for the interval.</param>
    public SequentialIntervalRateLimiter(SequentialIntervalRateLimiterOptions options, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.MinInterval, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfNegative(options.QueueLimit);

        _timeProvider = timeProvider;
        _minInterval = options.MinInterval;
        _queueLimit = options.QueueLimit;
        _nextAllowedTimestamp = timeProvider.GetTimestamp();
        _idleSinceTimestamp = _nextAllowedTimestamp;
        _timer = timeProvider.CreateTimer(
            static state => ((SequentialIntervalRateLimiter)state!).OnTimer(),
            this,
            Timeout.InfiniteTimeSpan,
            Timeout.InfiniteTimeSpan);
    }

    /// <inheritdoc />
    public override TimeSpan? IdleDuration
    {
        get
        {
            lock (_lock)
            {
                return _permitHeld || _queue.Count > 0
                    ? null
                    : _timeProvider.GetElapsedTime(_idleSinceTimestamp);
            }
        }
    }

    /// <inheritdoc />
    public override RateLimiterStatistics? GetStatistics()
    {
        lock (_lock)
        {
            return new RateLimiterStatistics
            {
                CurrentAvailablePermits = _permitHeld ? 0 : 1,
                CurrentQueuedCount = _queue.Count,
                TotalSuccessfulLeases = _successfulLeasesCount,
                TotalFailedLeases = _failedLeasesCount
            };
        }
    }

    /// <inheritdoc />
    protected override RateLimitLease AttemptAcquireCore(int permitCount)
    {
        ValidatePermitCount(permitCount);

        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (!CanGrantNow())
                return Fail();

            return permitCount == 0 ? EmptySuccessfulLease : Grant();
        }
    }

    /// <inheritdoc />
    protected override ValueTask<RateLimitLease> AcquireAsyncCore(int permitCount, CancellationToken cancellationToken)
    {
        ValidatePermitCount(permitCount);

        if (cancellationToken.IsCancellationRequested)
            return ValueTask.FromCanceled<RateLimitLease>(cancellationToken);

        Waiter waiter;
        lock (_lock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (CanGrantNow())
                return ValueTask.FromResult(permitCount == 0 ? EmptySuccessfulLease : Grant());

            // A zero-permit request only asks whether a permit is available right now.
            if (permitCount == 0 || _queue.Count >= _queueLimit)
                return ValueTask.FromResult(Fail());

            waiter = new Waiter(this);
            waiter.Node = _queue.AddLast(waiter);
            ScheduleNextGrant();
        }

        if (cancellationToken.CanBeCanceled)
        {
            waiter.Registration = cancellationToken.UnsafeRegister(
                static (state, token) => ((Waiter)state!).Limiter.CancelWaiter((Waiter)state!, token),
                waiter);
        }

        return new ValueTask<RateLimitLease>(waiter.Completion.Task);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (!disposing)
            return;

        List<Waiter> waiters;
        lock (_lock)
        {
            if (_disposed)
                return;

            _disposed = true;
            waiters = [.. _queue];
            _queue.Clear();
        }

        _timer.Dispose();

        foreach (var waiter in waiters)
        {
            waiter.Registration.Unregister();
            waiter.Completion.TrySetException(new ObjectDisposedException(nameof(SequentialIntervalRateLimiter)));
        }
    }

    /// <inheritdoc />
    protected override ValueTask DisposeAsyncCore()
    {
        Dispose(true);
        return ValueTask.CompletedTask;
    }

    private static void ValidatePermitCount(int permitCount)
    {
        if (permitCount is < 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(permitCount), permitCount, "Only 0 or 1 permit can be requested.");
    }

    // Must be called under _lock.
    private bool CanGrantNow() =>
        !_permitHeld && _queue.Count == 0 && _timeProvider.GetTimestamp() >= _nextAllowedTimestamp;

    // Must be called under _lock.
    private RateLimitLease Grant()
    {
        _permitHeld = true;
        _nextAllowedTimestamp = _timeProvider.GetTimestamp() + ToTimestampDelta(_minInterval);
        _successfulLeasesCount++;

        return new Lease(this, isAcquired: true);
    }

    // Must be called under _lock.
    private RateLimitLease Fail()
    {
        _failedLeasesCount++;
        return FailedLease;
    }

    private void Release()
    {
        lock (_lock)
        {
            _permitHeld = false;
            _idleSinceTimestamp = _timeProvider.GetTimestamp();
            ScheduleNextGrant();
        }
    }

    private void OnTimer()
    {
        lock (_lock)
        {
            ScheduleNextGrant();
        }
    }

    // Must be called under _lock. Grants the permit to the oldest waiter when the interval has elapsed,
    // otherwise arms the timer for the moment it does.
    private void ScheduleNextGrant()
    {
        if (_disposed || _permitHeld || _queue.Count == 0)
            return;

        var remaining = _nextAllowedTimestamp - _timeProvider.GetTimestamp();
        if (remaining > 0)
        {
            _timer.Change(FromTimestampDelta(remaining), Timeout.InfiniteTimeSpan);
            return;
        }

        var waiter = _queue.First!.Value;
        _queue.RemoveFirst();
        waiter.Registration.Unregister();

        // Continuations run asynchronously, so completing under the lock does not run caller code here.
        waiter.Completion.TrySetResult(Grant());
    }

    private void CancelWaiter(Waiter waiter, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            if (waiter.Node?.List is null)
                return;

            _queue.Remove(waiter.Node);
        }

        waiter.Completion.TrySetCanceled(cancellationToken);
    }

    private long ToTimestampDelta(TimeSpan value) =>
        (long)(value.TotalSeconds * _timeProvider.TimestampFrequency);

    private TimeSpan FromTimestampDelta(long timestampDelta)
    {
        var delay = TimeSpan.FromSeconds((double)timestampDelta / _timeProvider.TimestampFrequency);
        return delay > TimeSpan.Zero ? delay : TimeSpan.FromTicks(1);
    }

    private sealed class Waiter(SequentialIntervalRateLimiter limiter)
    {
        public TaskCompletionSource<RateLimitLease> Completion { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public LinkedListNode<Waiter>? Node { get; set; }

        public CancellationTokenRegistration Registration { get; set; }

        public SequentialIntervalRateLimiter Limiter { get; } = limiter;
    }

    private sealed class Lease(SequentialIntervalRateLimiter? limiter, bool isAcquired) : RateLimitLease
    {
        private int _disposed;

        public override bool IsAcquired => isAcquired;

        public override IEnumerable<string> MetadataNames => [];

        public override bool TryGetMetadata(string metadataName, out object? metadata)
        {
            metadata = null;
            return false;
        }

        protected override void Dispose(bool disposing)
        {
            if (limiter is not null && Interlocked.Exchange(ref _disposed, 1) == 0)
                limiter.Release();
        }
    }
}
