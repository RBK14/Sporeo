// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using MassTransit;
using Sporeo.BuildingBlocks.Application.Messaging.DomainEvents;

namespace Sporeo.Fixtures.Worker.Messaging.Leagues;

/// <summary>
/// Pauses a consumer after a series of <see cref="DependencyUnavailableException"/> failures in a row: every message,
/// including a redelivered one, waits until the pause is over before it reaches the consumer.
/// </summary>
/// <remarks>
/// Runs in the consumer pipe, inside the retries and redeliveries of the endpoint, so it sees every attempt; a kill
/// switch observes only the final fault after the redeliveries and would never stop the endpoint in time. With a
/// concurrent message limit of one the waiting message holds the whole endpoint, so the dependency is not called and
/// the queued messages keep their redeliveries. After a pause one attempt probes the dependency: its failure starts the
/// next pause at once, and any successful attempt ends the outage, so a new one again takes a full series.
/// </remarks>
/// <typeparam name="TConsumer">The type of the consumer.</typeparam>
/// <param name="settings">When to pause and for how long.</param>
/// <param name="timeProvider">The clock of the pause.</param>
internal sealed class DependencyOutagePauseFilter<TConsumer>(
    DependencyOutagePauseSettings settings,
    TimeProvider timeProvider) : IFilter<ConsumerConsumeContext<TConsumer>>
    where TConsumer : class
{
    private readonly Lock _lock = new();
    private int _consecutiveFailures;
    private bool _probing;
    private DateTimeOffset _pausedUntil = DateTimeOffset.MinValue;

    public async Task Send(ConsumerConsumeContext<TConsumer> context, IPipe<ConsumerConsumeContext<TConsumer>> next)
    {
        var remainingPause = GetRemainingPause();
        if (remainingPause > TimeSpan.Zero)
            await Task.Delay(remainingPause, timeProvider, context.CancellationToken);

        try
        {
            await next.Send(context);
        }
        catch (DependencyUnavailableException)
        {
            RecordFailure();
            throw;
        }

        RecordSuccess();
    }

    public void Probe(ProbeContext context)
    {
        var scope = context.CreateFilterScope("dependencyOutagePause");
        scope.Add("failuresBeforePause", settings.FailuresBeforePause);
        scope.Add("pauseDuration", settings.PauseDuration);
    }

    private TimeSpan GetRemainingPause()
    {
        lock (_lock)
            return _pausedUntil - timeProvider.GetUtcNow();
    }

    private void RecordFailure()
    {
        lock (_lock)
        {
            // After a pause the first attempt probes the dependency, so a single failure pauses again.
            if (!_probing && ++_consecutiveFailures < settings.FailuresBeforePause)
                return;

            _consecutiveFailures = 0;
            _probing = true;
            _pausedUntil = timeProvider.GetUtcNow() + settings.PauseDuration;
        }
    }

    private void RecordSuccess()
    {
        lock (_lock)
        {
            _consecutiveFailures = 0;
            _probing = false;
        }
    }
}
