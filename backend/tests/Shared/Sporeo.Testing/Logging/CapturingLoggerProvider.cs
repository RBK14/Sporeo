// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Sporeo.Testing.Logging;

/// <summary>
/// Records every log entry of the loggers it creates, so a test can check what a run leaves in the logs, for example
/// that a secret or the data of a user never reaches them.
/// </summary>
/// <remarks>
/// The loggers may be called from any thread; the entries are kept in the order they were logged. Scopes are not
/// recorded. Register it with <c>AddProvider</c>, together with <c>AddFilter&lt;CapturingLoggerProvider&gt;</c> when
/// a test must see entries below the minimum level of the configuration, or hand a logger of it straight to the class
/// under test with <see cref="CreateLogger{T}"/>.
/// </remarks>
public sealed class CapturingLoggerProvider : ILoggerProvider
{
    private readonly ConcurrentQueue<LogEntry> _entries = new();
    private readonly LogLevel _minimumLevel;

    /// <summary>
    /// Initializes a new instance of the <see cref="CapturingLoggerProvider"/> class.
    /// </summary>
    /// <param name="minimumLevel">The lowest level recorded; every level by default.</param>
    public CapturingLoggerProvider(LogLevel minimumLevel = LogLevel.Trace)
    {
        _minimumLevel = minimumLevel;
    }

    /// <summary>
    /// Gets a snapshot of the recorded entries, in the order they were logged.
    /// </summary>
    public IReadOnlyList<LogEntry> Entries => _entries.ToArray();

    /// <summary>
    /// Gets a snapshot of the <see cref="LogEntry.Text"/> of the recorded entries: each formatted message followed by
    /// its exception, if any.
    /// </summary>
    public IReadOnlyList<string> Messages => _entries.Select(entry => entry.Text).ToArray();

    /// <inheritdoc />
    public ILogger CreateLogger(string categoryName) => new CapturingLogger(categoryName, this);

    /// <summary>
    /// Creates a typed logger, named like the loggers of a logger factory, for a class that takes an
    /// <see cref="ILogger{TCategoryName}"/> without a container.
    /// </summary>
    /// <typeparam name="T">The category type.</typeparam>
    /// <returns>A logger that records into this provider.</returns>
    public ILogger<T> CreateLogger<T>() => new CapturingLogger<T>(this);

    /// <summary>
    /// Forgets the entries recorded so far, for example the ones of the arrange step.
    /// </summary>
    public void Clear() => _entries.Clear();

    /// <inheritdoc />
    public void Dispose()
    {
    }

    private void Record<TState>(
        string category,
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (IsEnabled(logLevel))
        {
            _entries.Enqueue(new LogEntry(category, logLevel, eventId, formatter(state, exception), exception));
        }
    }

    private bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None && logLevel >= _minimumLevel;

    private class CapturingLogger(string category, CapturingLoggerProvider provider) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => provider.IsEnabled(logLevel);

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            provider.Record(category, logLevel, eventId, state, exception, formatter);
    }

    // Logger<T> of a logger factory names the category after the full type name, with dots between nested types.
    private sealed class CapturingLogger<T>(CapturingLoggerProvider provider)
        : CapturingLogger(typeof(T).FullName!.Replace('+', '.'), provider), ILogger<T>;
}

/// <summary>
/// A log entry recorded by <see cref="CapturingLoggerProvider"/>.
/// </summary>
/// <param name="Category">The category of the logger, for example <c>System.Net.Http.HttpClient.Name.LogicalHandler</c>.</param>
/// <param name="Level">The level of the entry.</param>
/// <param name="EventId">The event identifier of the entry.</param>
/// <param name="Message">The formatted message, without the exception.</param>
/// <param name="Exception">The exception logged with the entry, if any.</param>
public sealed record LogEntry(string Category, LogLevel Level, EventId EventId, string Message, Exception? Exception)
{
    /// <summary>
    /// Gets the formatted message followed by the exception, as a console logger would write it, so a check that a
    /// value never reaches the logs also covers the exception messages and stack traces.
    /// </summary>
    public string Text => Exception is null ? Message : $"{Message} {Exception}";
}
