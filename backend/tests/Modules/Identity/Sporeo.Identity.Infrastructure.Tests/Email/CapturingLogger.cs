using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Sporeo.Identity.Infrastructure.Tests.Email;

/// <summary>
/// Keeps the formatted log entries, so tests can check what reaches the logs.
/// </summary>
internal sealed class CapturingLogger<T> : ILogger<T>
{
    private readonly ConcurrentQueue<Entry> _entries = new();

    public IReadOnlyList<Entry> Entries => _entries.ToArray();

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter) =>
        _entries.Enqueue(new Entry(logLevel, formatter(state, exception), exception));

    internal sealed record Entry(LogLevel Level, string Message, Exception? Exception);
}
