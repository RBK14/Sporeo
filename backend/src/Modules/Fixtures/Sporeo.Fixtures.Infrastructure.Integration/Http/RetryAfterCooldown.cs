// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Infrastructure.Integration.Http;

/// <summary>
/// Shared cooldown window after a provider <c>429</c> with <c>Retry-After</c>. Thread-safe;
/// <see cref="Extend"/> only moves the end forward.
/// </summary>
internal sealed class RetryAfterCooldown(TimeProvider timeProvider)
{
    private readonly Lock _lock = new();
    private DateTimeOffset _blockedUntil;

    /// <summary>
    /// Gets how long remains until the cooldown ends, or <see cref="TimeSpan.Zero"/> when clear.
    /// </summary>
    public TimeSpan Remaining
    {
        get
        {
            lock (_lock)
            {
                var remaining = _blockedUntil - timeProvider.GetUtcNow();
                return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
            }
        }
    }

    /// <summary>
    /// Extends the cooldown so it ends no earlier than <paramref name="duration"/> from now.
    /// </summary>
    public void Extend(TimeSpan duration)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(duration, TimeSpan.Zero);

        lock (_lock)
        {
            var proposedEnd = timeProvider.GetUtcNow() + duration;
            if (proposedEnd > _blockedUntil)
                _blockedUntil = proposedEnd;
        }
    }
}
