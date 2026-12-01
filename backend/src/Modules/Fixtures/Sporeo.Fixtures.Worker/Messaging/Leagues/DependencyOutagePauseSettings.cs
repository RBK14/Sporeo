// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

namespace Sporeo.Fixtures.Worker.Messaging.Leagues;

/// <summary>
/// When <see cref="DependencyOutagePauseFilter{TConsumer}"/> pauses its consumer and for how long.
/// </summary>
/// <remarks>
/// Fixed in code rather than configured: only the endpoint tests replace them, to observe a pause within seconds.
/// </remarks>
/// <param name="FailuresBeforePause">
/// How many failures in a row on an unavailable dependency start the first pause; after it a single failed probe
/// starts the next one.
/// </param>
/// <param name="PauseDuration">How long the consumer stays paused.</param>
internal sealed record DependencyOutagePauseSettings(int FailuresBeforePause, TimeSpan PauseDuration)
{
    /// <summary>
    /// Three leagues failing in a row on an unavailable provider pause the synchronization for five minutes.
    /// </summary>
    public static DependencyOutagePauseSettings Default { get; } = new(3, TimeSpan.FromMinutes(5));
}
