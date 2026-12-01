// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Net;

namespace Sporeo.Location.Infrastructure.Http;

/// <summary>
/// Sends one request at a time through a shared <see cref="Gate"/>, holding it until the response arrives, at least
/// a minimum interval after the previous request started — for providers that forbid parallel requests and require
/// a pause between them (for example Nominatim). When too many requests are waiting, it answers with a local
/// <c>429 Too Many Requests</c> without calling the provider.
/// </summary>
/// <param name="gate">The gate shared by every handler instance of one HTTP client.</param>
internal sealed class SequentialIntervalHandler(SequentialIntervalHandler.Gate gate) : DelegatingHandler
{
    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (!await gate.TryEnterAsync(cancellationToken))
            return new HttpResponseMessage(HttpStatusCode.TooManyRequests) { RequestMessage = request };

        try
        {
            return await base.SendAsync(request, cancellationToken);
        }
        finally
        {
            gate.Exit();
        }
    }

    /// <summary>
    /// Admits one caller at a time, at least <c>minInterval</c> after the previous admission (measured from that
    /// admission, not on fixed ticks), and lets at most <c>queueLimit</c> callers wait. It must be a singleton per
    /// HTTP client, because <c>IHttpClientFactory</c> recycles handler instances.
    /// </summary>
    /// <remarks>
    /// Waiters are served in arrival order: <see cref="SemaphoreSlim"/> completes asynchronous waiters FIFO and hands
    /// the released slot straight to the oldest one, so a newcomer cannot overtake them. Time is read from
    /// <see cref="TimeProvider"/>, so the gate is testable.
    /// </remarks>
    internal sealed class Gate
    {
        private readonly SemaphoreSlim _semaphore = new(1, 1);
        private readonly TimeSpan _minInterval;
        private readonly int _queueLimit;
        private readonly TimeProvider _timeProvider;
        private int _waitingCount;

        // Read and written only while holding _semaphore.
        private long _nextAllowedTimestamp;

        public Gate(TimeSpan minInterval, int queueLimit, TimeProvider timeProvider)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(minInterval, TimeSpan.Zero);
            ArgumentOutOfRangeException.ThrowIfNegative(queueLimit);
            ArgumentNullException.ThrowIfNull(timeProvider);

            _minInterval = minInterval;
            _queueLimit = queueLimit;
            _timeProvider = timeProvider;
            _nextAllowedTimestamp = timeProvider.GetTimestamp();
        }

        /// <summary>
        /// Waits for this caller's turn. Returns <see langword="false"/> immediately when the queue is full;
        /// after <see langword="true"/> the caller must call <see cref="Exit"/>.
        /// </summary>
        public async Task<bool> TryEnterAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var entered = _semaphore.Wait(0);
            if (entered && GetRemainingInterval() <= TimeSpan.Zero)
            {
                Admit();
                return true;
            }

            // A caller waiting for the slot or for the interval counts as queued until it is admitted.
            if (Interlocked.Increment(ref _waitingCount) > _queueLimit)
            {
                Interlocked.Decrement(ref _waitingCount);
                if (entered)
                    _semaphore.Release();
                return false;
            }

            try
            {
                if (!entered)
                {
                    await _semaphore.WaitAsync(cancellationToken);
                    entered = true;
                }

                var remaining = GetRemainingInterval();
                if (remaining > TimeSpan.Zero)
                    await Task.Delay(remaining, _timeProvider, cancellationToken);

                Admit();
                return true;
            }
            catch
            {
                if (entered)
                    _semaphore.Release();
                throw;
            }
            finally
            {
                Interlocked.Decrement(ref _waitingCount);
            }
        }

        /// <summary>
        /// Lets the next caller in once the interval since this caller's admission has elapsed.
        /// </summary>
        public void Exit() => _semaphore.Release();

        private TimeSpan GetRemainingInterval() =>
            _timeProvider.GetElapsedTime(_timeProvider.GetTimestamp(), _nextAllowedTimestamp);

        private void Admit() =>
            _nextAllowedTimestamp = _timeProvider.GetTimestamp() +
                                    (long)(_minInterval.TotalSeconds * _timeProvider.TimestampFrequency);
    }
}
