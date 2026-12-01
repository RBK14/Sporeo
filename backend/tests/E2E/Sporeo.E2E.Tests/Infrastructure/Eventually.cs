// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.E2E.Tests.Infrastructure;

/// <summary>
/// Waits for the outcome of background work by polling, never with fixed sleeps.
/// </summary>
public static class Eventually
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(500);

    /// <summary>
    /// Reads the value until it satisfies the condition, and returns it.
    /// </summary>
    /// <exception cref="TimeoutException">The condition was not met within the timeout; the message names it.</exception>
    public static async Task<T> Until<T>(
        Func<Task<T>> read,
        Func<T, bool> condition,
        string because,
        TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? DefaultTimeout);
        T value;
        Exception? lastError = null;

        while (true)
        {
            try
            {
                value = await read();
                if (condition(value))
                    return value;
                lastError = null;
            }
            catch (Exception exception) when (exception is HttpRequestException or InvalidOperationException)
            {
                // Still starting or not there yet: the next attempt may succeed.
                lastError = exception;
            }

            if (DateTime.UtcNow >= deadline)
                throw new TimeoutException($"Timed out waiting until {because}.", lastError);

            await Task.Delay(Interval);
        }
    }
}
