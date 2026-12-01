// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

using FluentAssertions;
using MassTransit;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Sporeo.BuildingBlocks.Application.Messaging.DomainEvents;
using Sporeo.Fixtures.Worker.Messaging.Leagues;

namespace Sporeo.Fixtures.Worker.Tests.Messaging.Leagues;

/// <summary>
/// Drives the filter on a fake clock: a paused attempt stays pending until the clock passes the end of the pause.
/// </summary>
public sealed class DependencyOutagePauseFilterTests
{
    private static readonly TimeSpan PauseDuration = TimeSpan.FromMinutes(5);

    private readonly FakeTimeProvider _timeProvider = new(DateTimeOffset.UtcNow);
    private readonly ScriptedPipe _next = new();
    private readonly DependencyOutagePauseFilter<TestConsumer> _filter;

    public DependencyOutagePauseFilterTests()
    {
        _filter = new DependencyOutagePauseFilter<TestConsumer>(
            new DependencyOutagePauseSettings(FailuresBeforePause: 3, PauseDuration),
            _timeProvider);
    }

    [Fact]
    public async Task Send_AfterFailuresBelowThreshold_ShouldNotPause()
    {
        await FailAsync(times: 2);

        _next.FailWithUnavailableDependency = false;
        var attempt = SendAsync();

        attempt.IsCompletedSuccessfully.Should().BeTrue();
        _next.Calls.Should().Be(3);
    }

    [Fact]
    public async Task Send_AfterThresholdFailures_ShouldWaitOutThePause()
    {
        await FailAsync(times: 3);

        _next.FailWithUnavailableDependency = false;
        var attempt = SendAsync();

        attempt.IsCompleted.Should().BeFalse();
        _timeProvider.Advance(PauseDuration);
        await attempt;
        _next.Calls.Should().Be(4);
    }

    [Fact]
    public async Task Send_WhenProbeAfterPauseFails_ShouldPauseAgainImmediately()
    {
        await FailAsync(times: 3);

        var probe = SendAsync();
        _timeProvider.Advance(PauseDuration);
        await probe.Invoking(attempt => attempt).Should().ThrowAsync<DependencyUnavailableException>();

        _next.FailWithUnavailableDependency = false;
        var attempt = SendAsync();

        attempt.IsCompleted.Should().BeFalse();
        _next.Calls.Should().Be(4);
        _timeProvider.Advance(PauseDuration);
        await attempt;
        _next.Calls.Should().Be(5);
    }

    [Fact]
    public async Task Send_WhenProbeAfterPauseSucceeds_ShouldRequireAFullSeriesAgain()
    {
        await FailAsync(times: 3);

        _next.FailWithUnavailableDependency = false;
        var probe = SendAsync();
        _timeProvider.Advance(PauseDuration);
        await probe;

        await FailAsync(times: 2);
        _next.FailWithUnavailableDependency = false;
        SendAsync().IsCompletedSuccessfully.Should().BeTrue();

        await FailAsync(times: 3);
        _next.FailWithUnavailableDependency = false;
        SendAsync().IsCompleted.Should().BeFalse();
    }

    private async Task FailAsync(int times)
    {
        _next.FailWithUnavailableDependency = true;

        for (var attempt = 0; attempt < times; attempt++)
            await SendAsync().Invoking(task => task).Should().ThrowAsync<DependencyUnavailableException>();
    }

    private Task SendAsync() => _filter.Send(Substitute.For<ConsumerConsumeContext<TestConsumer>>(), _next);

    public sealed class TestConsumer;

    private sealed class ScriptedPipe : IPipe<ConsumerConsumeContext<TestConsumer>>
    {
        public bool FailWithUnavailableDependency { get; set; }

        public int Calls { get; private set; }

        public Task Send(ConsumerConsumeContext<TestConsumer> context)
        {
            Calls++;

            return FailWithUnavailableDependency
                ? Task.FromException(new DependencyUnavailableException("unavailable"))
                : Task.CompletedTask;
        }

        public void Probe(ProbeContext context)
        {
        }
    }
}
