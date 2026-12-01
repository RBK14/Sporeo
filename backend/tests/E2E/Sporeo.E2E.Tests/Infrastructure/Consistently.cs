// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.E2E.Tests.Infrastructure;

/// <summary>
/// Checks that background work leaves something unchanged, where no event marks that the work is over: the condition
/// must hold on every read for the whole period.
/// </summary>
public static class Consistently
{
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(500);

    /// <exception cref="InvalidOperationException">The condition stopped holding; the message names it.</exception>
    public static async Task For<T>(TimeSpan period, Func<Task<T>> read, Func<T, bool> condition, string because)
    {
        var deadline = DateTime.UtcNow + period;

        while (true)
        {
            var value = await read();
            if (!condition(value))
                throw new InvalidOperationException($"Expected {because}, but it changed: {value}");

            if (DateTime.UtcNow >= deadline)
                return;

            await Task.Delay(Interval);
        }
    }
}
