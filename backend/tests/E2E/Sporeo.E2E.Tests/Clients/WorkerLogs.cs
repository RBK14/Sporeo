// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;
using Aspire.Hosting.ApplicationModel;

namespace Sporeo.E2E.Tests.Clients;

/// <summary>
/// The console log of the worker, collected for the whole run.
/// </summary>
/// <remarks>
/// For outcomes that change nothing a test could read through the API, such as a catalog refresh skipped or failed:
/// the line the worker logs at the end of the job is the only evidence that the job ran. A test takes a
/// <see cref="Mark"/> before it acts and waits for the line after it.
/// </remarks>
public sealed class WorkerLogs : IAsyncDisposable
{
    private readonly ConcurrentQueue<string> _lines = new();
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _collecting;

    public WorkerLogs(ResourceLoggerService loggerService, string workerResourceId)
    {
        _collecting = Task.Run(async () =>
        {
            try
            {
                await foreach (var batch in loggerService.WatchAsync(workerResourceId).WithCancellation(_stop.Token))
                {
                    foreach (var line in batch)
                        _lines.Enqueue(line.Content);
                }
            }
            catch (OperationCanceledException)
            {
            }
        });
    }

    /// <summary>The position after the lines logged so far.</summary>
    public int Mark() => _lines.Count;

    /// <summary>
    /// Waits for a line containing the text, logged after the mark.
    /// </summary>
    /// <exception cref="TimeoutException">No such line was logged within the timeout.</exception>
    public async Task WaitForAsync(string text, int after, TimeSpan? timeout = null)
    {
        var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(30));

        while (!_lines.Skip(after).Any(line => line.Contains(text, StringComparison.Ordinal)))
        {
            if (DateTime.UtcNow >= deadline)
            {
                var recent = string.Join(Environment.NewLine, _lines.Skip(after).TakeLast(15));
                throw new TimeoutException(
                    $"The worker did not log \"{text}\" in time ({_lines.Count} lines in all, {after} before the mark). " +
                    $"Its last lines after the mark:{Environment.NewLine}{recent}");
            }

            await Task.Delay(TimeSpan.FromMilliseconds(250));
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        await _collecting;
        _stop.Dispose();
    }
}
